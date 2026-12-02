
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Chat.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace FieldStaff.Infrastructure.ExternalServices.Groq
{
    public class GroqChatClient : IGroqChatClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public GroqChatClient(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<GroqChatCompletionResponseDto> GetCompletionAsync(
            List<GroqChatMessageDto> messages,
            object[] tools)
        {
            var requestBody = CreateRequestBody(
                messages,
                tools,
                false);

            var json = JsonSerializer.Serialize(
                requestBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            using var request = CreateRequest(json);

            using var response = await _httpClient.SendAsync(request);

            var responseContent =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Groq API returned {(int)response.StatusCode}: " +
                    responseContent);
            }

            using var document = JsonDocument.Parse(responseContent);

            var choice = document.RootElement.GetProperty("choices")[0];
            var message = choice.GetProperty("message");

            var result = new GroqChatCompletionResponseDto
            {
                FinishReason = choice.GetProperty("finish_reason")
                    .GetString(),

                Content = message.TryGetProperty(
                    "content", out var contentElement)
                    && contentElement.ValueKind == JsonValueKind.String
                        ? contentElement.GetString()
                        : null
            };

            if (message.TryGetProperty(
                "tool_calls", out var toolCallsElement))
            {
                foreach (var toolCall in toolCallsElement.EnumerateArray())
                {
                    var function = toolCall.GetProperty("function");

                    result.ToolCalls.Add(new GroqToolCallDto
                    {
                        Id = toolCall.GetProperty("id").GetString()
                            ?? string.Empty,

                        Type = toolCall.GetProperty("type").GetString()
                            ?? "function",

                        Function = new GroqFunctionCallDto
                        {
                            Name = function.GetProperty("name").GetString()
                                ?? string.Empty,

                            Arguments = function.GetProperty("arguments")
                                .GetString() ?? "{}"
                        }
                    });
                }
            }

            return result;
        }

        public async Task<GroqChatCompletionResponseDto>
            GetStreamingCompletionAsync(
                List<GroqChatMessageDto> messages,
                object[] tools,
                Func<string, Task> onContent)
        {
            var requestBody = CreateRequestBody(
                messages,
                tools,
                true);

            var json = JsonSerializer.Serialize(
                requestBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            using var request = CreateRequest(json);

            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent =
                    await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"Groq API returned {(int)response.StatusCode}: " +
                    errorContent);
            }

            using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);

            var result = new GroqChatCompletionResponseDto();

            var toolCalls = new SortedDictionary<int, GroqToolCallDto>();

            string? line;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (!line.StartsWith("data:"))
                    continue;

                var data = line.Substring(5).Trim();

                if (data == "[DONE]")
                    break;

                if (string.IsNullOrWhiteSpace(data))
                    continue;

                using var document = JsonDocument.Parse(data);

                var root = document.RootElement;

                if (!root.TryGetProperty("choices", out var choices) ||
                    choices.GetArrayLength() == 0)
                {
                    continue;
                }

                var choice = choices[0];

                if (choice.TryGetProperty(
                    "finish_reason", out var finishReason) &&
                    finishReason.ValueKind == JsonValueKind.String)
                {
                    result.FinishReason = finishReason.GetString();
                }

                if (!choice.TryGetProperty("delta", out var delta))
                    continue;

                // Accumulate streamed text.
                if (delta.TryGetProperty(
                    "content", out var contentElement) &&
                    contentElement.ValueKind == JsonValueKind.String)
                {
                    var content = contentElement.GetString();

                    if (!string.IsNullOrEmpty(content))
                    {
                        result.Content = (result.Content ?? string.Empty)
                            + content;

                        await onContent(content);
                    }
                }

                // Accumulate streamed tool calls.
                if (delta.TryGetProperty(
                    "tool_calls", out var toolCallsElement))
                {
                    foreach (var toolCall in toolCallsElement.EnumerateArray())
                    {
                        int index = toolCall.GetProperty("index").GetInt32();

                        if (!toolCalls.TryGetValue(index, out var existingCall))
                        {
                            existingCall = new GroqToolCallDto();
                            toolCalls[index] = existingCall;
                        }

                        if (toolCall.TryGetProperty("id", out var idElement))
                        {
                            existingCall.Id += idElement.GetString()
                                ?? string.Empty;
                        }

                        if (toolCall.TryGetProperty("type", out var typeElement))
                        {
                            existingCall.Type = typeElement.GetString()
                                ?? "function";
                        }

                        if (toolCall.TryGetProperty(
                            "function", out var functionElement))
                        {
                            if (functionElement.TryGetProperty(
                                "name", out var nameElement))
                            {
                                existingCall.Function.Name +=
                                    nameElement.GetString() ?? string.Empty;
                            }

                            if (functionElement.TryGetProperty(
                                "arguments", out var argumentsElement))
                            {
                                existingCall.Function.Arguments =
                                    (existingCall.Function.Arguments == "{}"
                                        ? string.Empty
                                        : existingCall.Function.Arguments)
                                    + (argumentsElement.GetString()
                                        ?? string.Empty);
                            }
                        }
                    }
                }
            }

            result.ToolCalls = toolCalls.Values.ToList();

            foreach (var toolCall in result.ToolCalls)
            {
                if (string.IsNullOrWhiteSpace(
                    toolCall.Function.Arguments))
                {
                    toolCall.Function.Arguments = "{}";
                }
            }

            return result;
        }

        private object CreateRequestBody(
            List<GroqChatMessageDto> messages,
            object[] tools,
            bool stream)
        {
            var apiKey = _configuration["Groq:ApiKey"];
            var model = _configuration["Groq:Model"];

            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException(
                    "Groq API Key is not configured.");

            if (string.IsNullOrWhiteSpace(model))
                throw new InvalidOperationException(
                    "Groq model is not configured.");

            return new
            {
                model,
                messages,
                tools,
                tool_choice = "auto",
                temperature = 0.3,
                max_tokens = 1024,
                stream
            };
        }

        private HttpRequestMessage CreateRequest(string json)
        {
            var apiKey = _configuration["Groq:ApiKey"];

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            return request;
        }
    }
}
