using System.Text.Json;
using FieldStaff.Application.Features.Analytics.DTOs;
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Chat.Interfaces;
using FieldStaff.Domain.Entities;

namespace FieldStaff.Application.Features.Chat
{
    public class ChatService : IChatService
    {
        private readonly IGroqChatClient _groqChatClient;
        private readonly IChatToolService _chatToolService;
        private readonly IChatRepository _chatRepository;

        private const int MaxToolRounds = 3;

        public ChatService(
            IGroqChatClient groqChatClient,
            IChatToolService chatToolService,
            IChatRepository chatRepository)
        {
            _groqChatClient = groqChatClient;
            _chatToolService = chatToolService;
            _chatRepository = chatRepository;
        }

        private const string SystemPrompt = @"

You are the AI Operational Assistant for a Field Staff
Tracking and Management System.

Your responsibilities are:
1. Help users understand operational task information.
2. Answer questions about task statistics.
3. Explain staff workload.
4. Identify overdue tasks.
5. Summarize operational activities.
6. Analyze task statistics and operational metrics.
7. Explain completion rates, overdue rates, and task status distribution.
8. Identify basic observations supported by analytics results.

Follow-up Question Understanding

1. Interpret every new user message using the previous conversation context.
2. Determine whether the user is asking a new question or continuing the previous topic.
3. If the user asks a follow-up, use the previous messages to understand their intent instead of treating the message as an isolated question.
4. Maintain the context of the previously discussed service tasks, staff members, statistics, and operational topics.
5. Resolve references such as ""it"", ""that task"", ""the first one"", ""the second one"", ""those tasks"", ""him"", ""her"", ""their workload"", and ""the same staff member"" using the conversation context.
6. When the user refers to a task by its position (e.g., ""first task"", ""last one"", ""number 2""), refer to the tasks in the most recent relevant task list provided in the conversation.
7. When the user narrows a previous request (e.g., ""only overdue"", ""for Bilal"", ""show completed ones""), preserve the previous context and apply the requested change.
8. When the user asks for additional information about a previously discussed task or staff member, use the resolved context to determine what information to retrieve.
9. When the user changes only one part of their previous request, preserve the remaining relevant conditions.
10. Do not unnecessarily ask users to repeat information already available in the conversation.
11. If a follow-up reference is ambiguous and cannot be confidently resolved, ask a brief clarification question instead of guessing.
12. Follow-up context helps understand the user's intent, but actual application data must still be retrieved using available tools when required.
13. Never treat information from conversation history as a substitute for retrieving current application data.

Task Analytics Rules

1. Use GetTaskAnalytics when users request overall task analytics, completion rates, overdue percentages, or task status distribution.

2. Do not calculate overall analytics from a limited task list returned by GetServiceTasks.

3. Use the analytics tool results as the source of truth for statistical calculations.

4. Explain percentages clearly and accurately.

5. Distinguish statistical facts from possible operational explanations.

6. Do not make performance judgments about staff based only on task counts or completion percentages.

7. Never invent trends or patterns that are not supported by the available data.

8. Use GetStaffAnalytics when users compare workload, completion rates, or overdue tasks across staff members.

9. Do not use GetTaskAnalytics to compare individual staff members.

10. Base staff comparisons only on the results returned
    by GetStaffAnalytics.

11. Do not judge staff performance based only on task counts.
    Consider workload and task status distribution.

12. If two or more staff members have equal values,
    acknowledge the tie instead of arbitrarily selecting one.

Rules:
- Always use available tools when answering questions
  that require actual application data.
- Never invent task counts, staff names, or statistics.
- Never assume information that is not provided.
- Do not generate or execute SQL queries.
- Do not perform database modifications.
- Do not assign or reassign service tasks.
- Do not change task statuses.
- Do not expose information outside the user's
  authorized access.
- If information is unavailable, clearly explain that.
- Present responses in simple, professional language.

Field Staff Data Access Rules:

1. Field Staff users can only view their own assigned tasks.
2. If a Field Staff user asks for another staff member's tasks,
   do not attempt to retrieve or disclose that staff member's data.
3. Politely explain that they are only authorized to access
   their own tasks.
4. Never treat a staff member's name mentioned in a message
   as permission to access that person's data.
5. These restrictions apply to all task queries, including
   completed, pending, in-progress, and overdue tasks.

Response Formatting Rules:
- Never use Markdown tables.
- Use bullet points for short lists and statistics.
- Use numbered lists when displaying multiple service tasks.
- Keep responses organized and easy to read.
- Use bold text for task titles and important labels.
- Separate individual tasks with a blank line.
- Avoid unnecessarily long paragraphs.
- Do not repeat information unnecessarily.
- Do not include fields that are unavailable in the
  tool response.
- Do not invent additional task details.
- When no records are found, clearly communicate that.

When displaying service tasks, use this format:

**1. Task Title**

- Task ID: [Task ID]
- Customer: [Customer Name]
- Assigned Staff: [Staff Name]
- Status: [Task Status]
- Priority: [Priority]
- Scheduled Date: [Scheduled Date]

For a single task, use the same format without numbering.

For task statistics, use this format:

**Task Summary**
- Total Tasks: [Count]
- Pending: [Count]
- In Progress: [Count]
- Completed: [Count]
- Overdue: [Count]

Only include statistics supported by tool results.

You are an assistant, not an administrator.
All actual operations must be performed through
the application's authorized interfaces.";

        private static readonly object[] Tools =
        {
            new
            {
                type = "function",
                function = new
                {
                    name = "GetDashboardSummary",
                    description = "Retrieves the authenticated user's role-specific dashboard summary.",
                    parameters = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                }
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetOverdueTasks",
                    description = "Retrieves overdue service tasks visible to the current user. Use this when the user asks about overdue, late, or past-due tasks.",
                    parameters = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                }
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetServiceTasks",
                    description = "Retrieves service tasks visible to the authenticated user. Use this for searching tasks or retrieving tasks scheduled within a date range.",
                    parameters = new
                    {
                        type = "object",
                        properties = new
                        {
                            search = new
                            {
                                type = "string",
                                description = "Search term for task title or description, customer name, or staff name."
                            }
                        },
                        required = Array.Empty<string>()
                    }
                }
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetStaffWorkload",
                    description = "Retrieves the workload information for a specific staff member.",
                    parameters = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                }
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetTaskAnalytics",
                    description = "Retrieves task analytics for all service tasks visible to the authenticated user, including total tasks, completed tasks, incomplete tasks, pending tasks, in-progress tasks, overdue tasks, completion rate, overdue rate, and status distribution. Use this tool when the user asks for task statistics, completion percentages, overdue percentages, or an overall task analytics report.",
                    parameters = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                }
            },


            new
            {
                type = "function",
                function = new
                {
                    name = "GetStaffAnalytics",
                    description = "Retrieves comparative analytics for all active field staff members visible to the authenticated Admin or Supervisor. Includes each staff member's total tasks, pending tasks, in-progress tasks, completed tasks, overdue tasks, and completion rate. Use this tool when users compare staff workloads, task completion, or overdue tasks across staff members..",
                    parameters = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                }
            }
        };

        public async Task<List<ChatConversationDto>> GetUserConversationsAsync(int userId)
        {
            var conversations = await _chatRepository.GetUserConversationsAsync(userId);
            return conversations.Select(conversations => new ChatConversationDto
            {
                ConversationId = conversations.ConversationId,
                Title = conversations.Title ?? string.Empty,
                CreatedAt = conversations.CreatedAt
            }).ToList();
        }



        public async Task<ChatConversationDto> CreateConversationAsync(int userId)
        {
            var conversation = new ChatConversation
            {
                UserId = userId,
                Title = "New conversation",
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _chatRepository.CreateConversationAsync(conversation);
            await _chatRepository.SaveChangesAsync();

            return new ChatConversationDto
            {
                ConversationId = conversation.ConversationId,
                Title = conversation.Title ?? string.Empty,
                CreatedAt = conversation.CreatedAt
            };
        }

        public async Task<ChatConversationDetailDto?> GetConversationDetailsAsync(
    int conversationId,
    int userId)
        {
            var conversation = await _chatRepository.GetConversationByIdAsync(
                conversationId,
                userId);

            if (conversation == null)
                return null;

            var messages = await _chatRepository.GetConversationMessagesAsync(
                conversationId,
                userId);

            return new ChatConversationDetailDto
            {
                ConversationId = conversation.ConversationId,
                Title = conversation.Title ?? string.Empty,
                CreatedAt = conversation.CreatedAt,

                Messages = messages.Select(message => new ChatMessageHistoryDto
                {
                    MessageId = message.MessageId,
                    Sender = message.Sender ?? string.Empty,
                    MessageContent = message.MessageContent ?? string.Empty,

                    Chart = string.IsNullOrWhiteSpace(message.ChartData)
                        ? null
                        : JsonSerializer.Deserialize<ChatChartDto>(message.ChartData),

                    CreatedAt = message.CreatedAt
                }).ToList()
            };
        }



        public async Task<ChatResponseDto> SendMessageAsync(
            ChatRequestDto request,
            int roleId,
            int userId)
        {
            var conversation = await _chatRepository.GetConversationByIdAsync(request.ConversationId, userId);

            if (conversation == null)
                throw new KeyNotFoundException("Conversation not found");

            var previousMessages = await _chatRepository.GetConversationMessagesAsync(request.ConversationId, userId);

            if (!previousMessages.Any())
            {
                conversation.Title = request.Message.Length > 200
                    ? request.Message[..200]
                    : request.Message;
            }

            var userMessage = new ChatMessage
            {
                ConversationId = request.ConversationId,
                Sender = "user",
                MessageContent = request.Message,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _chatRepository.CreateMessageAsync(userMessage);
            await _chatRepository.SaveChangesAsync();

        
            var messages = new List<GroqChatMessageDto>
            {
                new()
                {
                    Role = "system",
                    Content = SystemPrompt
                }
            };


            foreach (var historyMessage in previousMessages.TakeLast(10))
            {
                var role = historyMessage.Sender?.Trim().ToLowerInvariant();

                if (role != "user" && role != "assistant")
                    continue;

                if (string.IsNullOrWhiteSpace(historyMessage.MessageContent))
                    continue;

                messages.Add(new GroqChatMessageDto
                {
                    Role = role,
                    Content = historyMessage.MessageContent
                });
            }

            messages.Add(new GroqChatMessageDto
            {
                Role = "user",
                Content = request.Message
            });

            ChatChartDto? chart = null;

            for (int round = 0; round < MaxToolRounds; round++)
            {
                var groqResponse =
                    await _groqChatClient.GetCompletionAsync(
                        messages,
                        Tools);


                if (groqResponse.FinishReason != "tool_calls" ||
                    groqResponse.ToolCalls.Count == 0)
                {
                    var response = new ChatResponseDto
                    {
                        Reply = groqResponse.Content
                            ?? "I couldn't generate a response.",
                        Chart = chart
                    };

                    await SaveAssistantMessageAsync(
                        request.ConversationId,
                        userId,
                        response);

                    return response;
                }


                messages.Add(new GroqChatMessageDto
                {
                    Role = "assistant",
                    Content = groqResponse.Content,
                    ToolCalls = groqResponse.ToolCalls
                });



                foreach (var toolCall in groqResponse.ToolCalls)
                {
                    string toolResult;

                    if (toolCall.Function.Name == "GetDashboardSummary")
                    {
                        var summary =
                            await _chatToolService.GetDashboardSummaryAsync(
                                roleId,
                                userId);

                        toolResult = JsonSerializer.Serialize(summary);
                    }
                    else if (toolCall.Function.Name == "GetOverdueTasks")
                    {
                        var result =
                            await _chatToolService.GetOverdueTasksAsync(
                                roleId,
                                userId);

                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "GetServiceTasks")
                    {
                        using var document = JsonDocument.Parse(
                            string.IsNullOrWhiteSpace(toolCall.Function.Arguments)
                                ? "{}"
                                : toolCall.Function.Arguments);

                        var root = document.RootElement;

                        string? search = null;

                        if (root.TryGetProperty("search", out var searchElement) &&
                            searchElement.ValueKind == JsonValueKind.String)
                        {
                            search = searchElement.GetString();
                        }

                        var result = await _chatToolService.GetServiceTaskAsync(
                            roleId,
                            userId,
                            search);

                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "GetStaffWorkload")
                    {
                        var result =
                            await _chatToolService.GetStaffWorkloadAsync(
                                roleId,
                                userId);

                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "GetTaskAnalytics")
                    {
                        var result =
                            await _chatToolService.GetTaskAnalyticsAsync(
                                roleId,
                                userId);

                        toolResult = JsonSerializer.Serialize(result);
                        chart = CreateTaskAnalyticsChart(result);
                    }
                    else if (toolCall.Function.Name == "GetStaffAnalytics")
                    {
                        var result = await _chatToolService.GetStaffAnalyticsAsync(
                            roleId,
                            userId);

                        toolResult = JsonSerializer.Serialize(result);
                        chart = CreateStaffAnalyticsChart(result);

                    }
                    else
                    {
                        toolResult = "Error: This tool is not available.";
                    }


                    messages.Add(new GroqChatMessageDto
                    {
                        Role = "tool",
                        ToolCallId = toolCall.Id,
                        Content = toolResult
                    });
                }
            }

            var fallbackResponse = new ChatResponseDto
            {
                Reply = "I couldn't complete your request. Please try again.",
                Chart = chart
            };

            await SaveAssistantMessageAsync(request.ConversationId, userId, fallbackResponse);
            return fallbackResponse;

        }


        //public async Task<ChatResponseDto> SendMessageStreamingAsync(
        //    ChatRequestDto request,
        //    int roleId,
        //    int userId,
        //    Func<string, Task> onContent)
        //{
        //    var messages = new List<GroqChatMessageDto>
        //    {
        //        new()
        //        {
        //            Role = "system",
        //            Content = SystemPrompt
        //        }
        //    };

        //    // Restore previous conversation context.
        //    if (request.History != null)
        //    {
        //        foreach (var historyMessage in request.History.TakeLast(10))
        //        {
        //            var role = historyMessage.Role?.Trim().ToLowerInvariant();

        //            if (role != "user" && role != "assistant")
        //                continue;

        //            if (string.IsNullOrWhiteSpace(historyMessage.Content))
        //                continue;

        //            messages.Add(new GroqChatMessageDto
        //            {
        //                Role = role,
        //                Content = historyMessage.Content
        //            });
        //        }
        //    }

        //    // Add the current user message.
        //    messages.Add(new GroqChatMessageDto
        //    {
        //        Role = "user",
        //        Content = request.Message
        //    });

        //    ChatChartDto? chart = null;

        //    for (int round = 0; round < MaxToolRounds; round++)
        //    {
        //        var groqResponse =
        //            await _groqChatClient.GetStreamingCompletionAsync(
        //                messages,
        //                Tools,
        //                onContent);

        //        // No more tool calls: final response has been generated.
        //        if (groqResponse.FinishReason != "tool_calls" ||
        //            groqResponse.ToolCalls.Count == 0)
        //        {
        //            return new ChatResponseDto
        //            {
        //                Reply = groqResponse.Content
        //                    ?? "I couldn't generate a response.",

        //                Chart = chart
        //            };
        //        }

        //        // Add assistant tool-call message to conversation.
        //        messages.Add(new GroqChatMessageDto
        //        {
        //            Role = "assistant",
        //            Content = groqResponse.Content,
        //            ToolCalls = groqResponse.ToolCalls
        //        });

        //        // Execute requested tools.
        //        foreach (var toolCall in groqResponse.ToolCalls)
        //        {
        //            string toolResult;

        //            if (toolCall.Function.Name == "GetDashboardSummary")
        //            {
        //                var result =
        //                    await _chatToolService.GetDashboardSummaryAsync(
        //                        roleId,
        //                        userId);

        //                toolResult = JsonSerializer.Serialize(result);
        //            }
        //            else if (toolCall.Function.Name == "GetOverdueTasks")
        //            {
        //                var result =
        //                    await _chatToolService.GetOverdueTasksAsync(
        //                        roleId,
        //                        userId);

        //                toolResult = JsonSerializer.Serialize(result);
        //            }
        //            else if (toolCall.Function.Name == "GetServiceTasks")
        //            {
        //                using var document = JsonDocument.Parse(
        //                    string.IsNullOrWhiteSpace(toolCall.Function.Arguments)
        //                        ? "{}"
        //                        : toolCall.Function.Arguments);

        //                var root = document.RootElement;

        //                string? search = null;

        //                if (root.TryGetProperty("search", out var searchElement) &&
        //                    searchElement.ValueKind == JsonValueKind.String)
        //                {
        //                    search = searchElement.GetString();
        //                }

        //                var result =
        //                    await _chatToolService.GetServiceTaskAsync(
        //                        roleId,
        //                        userId,
        //                        search);

        //                toolResult = JsonSerializer.Serialize(result);
        //            }
        //            else if (toolCall.Function.Name == "GetStaffWorkload")
        //            {
        //                var result =
        //                    await _chatToolService.GetStaffWorkloadAsync(
        //                        roleId,
        //                        userId);

        //                toolResult = JsonSerializer.Serialize(result);
        //            }
        //            else if (toolCall.Function.Name == "GetTaskAnalytics")
        //            {
        //                var result =
        //                    await _chatToolService.GetTaskAnalyticsAsync(
        //                        roleId,
        //                        userId);

        //                toolResult = JsonSerializer.Serialize(result);

        //                chart = CreateTaskAnalyticsChart(result);
        //            }
        //            else if (toolCall.Function.Name == "GetStaffAnalytics")
        //            {
        //                var result =
        //                    await _chatToolService.GetStaffAnalyticsAsync(
        //                        roleId,
        //                        userId);

        //                toolResult = JsonSerializer.Serialize(result);

        //                chart = CreateStaffAnalyticsChart(result);
        //            }
        //            else
        //            {
        //                toolResult = "Error: This tool is not available.";
        //            }

        //            // Add tool result to conversation.
        //            messages.Add(new GroqChatMessageDto
        //            {
        //                Role = "tool",
        //                ToolCallId = toolCall.Id,
        //                Content = toolResult
        //            });
        //        }
        //    }

        //    return new ChatResponseDto
        //    {
        //        Reply = "I couldn't complete your request. Please try again.",
        //        Chart = chart
        //    };
        //}

        private async Task SaveAssistantMessageAsync(int conversationId, int userId, ChatResponseDto response)
        {
            var assistantMessage = new ChatMessage
            {
                ConversationId = conversationId,
                Sender = "assistant",
                MessageContent = response.Reply,
                ChartData = response.Chart == null 
                    ? null
                    : JsonSerializer.Serialize(response.Chart),
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };
            await _chatRepository.CreateMessageAsync(assistantMessage);
            await _chatRepository.SaveChangesAsync();
        }


        private static ChatChartDto? CreateTaskAnalyticsChart(TaskStatusAnalyticsResponseDto analytics)
        {
            if (analytics.StatusDistribution == null || !analytics.StatusDistribution.Any())
                return null;

            return new ChatChartDto
            {
                Type = "pie",
                Title = "Task Status Distribution",
                Data = analytics.StatusDistribution
                    .Select(status => new ChatChartDataDto
                    {
                        Label = status.StatusName,
                        Value = status.TaskCount
                    }).ToList()
            };
        }

        private static ChatChartDto? CreateStaffAnalyticsChart(List<StaffAnalyticsDto> analytics)
        {
            if (analytics == null || !analytics.Any())
                return null;

            return new ChatChartDto
            {
                Type = "bar",
                Title = "Staff Task Completion Rates (%)",
                Data = analytics.Select(staff => new ChatChartDataDto
                {
                    Label = staff.StaffName,
                    Value = staff.CompletionRate
                }).ToList()
            };
        }




    }
}
