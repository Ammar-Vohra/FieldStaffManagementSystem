using System.Text.Json;
using DocumentFormat.OpenXml.Office2021.PowerPoint.Comment;
using FieldStaff.Application.Features.Analytics.DTOs;
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Chat.Interfaces;
using FieldStaff.Application.Features.ServiceTasks.DTOs;
using FieldStaff.Domain.Entities;

namespace FieldStaff.Application.Features.Chat
{
    public class ChatService : IChatService
    {
        private readonly IGroqChatClient _groqChatClient;
        private readonly IChatToolService _chatToolService;
        private readonly IChatRepository _chatRepository;

        private const int MaxToolRounds = 3;
        private const string CreateServiceTaskOperation = "CreateServiceTask";
        private const string CollectingDetailsState = "CollectingDetails";
        private const string AwaitingConfirmationState = "AwaitingConfirmation";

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
9. Help users prepare service task creation requests.

Follow-up Question Understanding

1. Interpret every new user message using the previous conversation context.
2. Determine whether the user is asking a new question or continuing the previous topic.
3. If the user asks a follow-up, use previous messages to understand their intent.
4. Maintain context of previously discussed service tasks, staff members, statistics, and operational topics.
5. Resolve references such as ""it"", ""that task"", ""the first one"", ""the second one"", ""those tasks"", ""him"", ""her"", and ""their workload"" using conversation context.
6. When the user refers to a task by position, refer to the most recent relevant task list.
7. When the user narrows a previous request, preserve the previous context and apply the requested change.
8. When the user asks for additional information about a previously discussed task or staff member, use the resolved context.
9. When the user changes only one part of their previous request, preserve the remaining relevant conditions.
10. Do not unnecessarily ask users to repeat information already available.
11. If a follow-up reference is ambiguous, ask a brief clarification question.
12. Follow-up context helps understand intent, but actual application data must still be retrieved using available tools.
13. Never treat conversation history as a substitute for current application data.

Task Analytics Rules

1. Use GetTaskAnalytics when users request overall task analytics, completion rates, overdue percentages, or task status distribution.
2. Do not calculate overall analytics from a limited task list returned by GetServiceTasks.
3. Use analytics tool results as the source of truth.
4. Explain percentages clearly and accurately.
5. Distinguish statistical facts from possible operational explanations.
6. Do not make performance judgments based only on task counts or completion percentages.
7. Never invent trends or patterns.
8. Use GetStaffAnalytics when users compare workload, completion rates, or overdue tasks across staff members.
9. Do not use GetTaskAnalytics to compare individual staff members.
10. Base staff comparisons only on GetStaffAnalytics results.
11. Consider workload and task status distribution.
12. Acknowledge ties instead of arbitrarily selecting one staff member.

Service Task Creation Rules

1. When the user expresses an intention to create a new service task, use PrepareCreateServiceTask.
2. Extract every task detail provided by the user:
   - Title
   - Description
   - Customer name
   - Assigned field staff name
   - Status name
   - Priority name
   - Scheduled date
3. Pass all available details to PrepareCreateServiceTask.
4. Fields not provided by the user should be omitted or left empty.
5. Details may be provided across multiple messages. Preserve previously provided details and include newly provided details when calling the preparation tool again.
6. Never invent missing information.
7. The preparation tool resolves names into IDs using application lookup APIs.
8. Never invent CustomerId, AssignedStaffId, TaskStatusId, or TaskPriorityId.
9. Only active customers, active FieldStaff users, active statuses, and active priorities are valid.
10. Any active task status returned by the application may be selected. Do not restrict creation to Pending.
11. If a name cannot be matched or multiple records match, ask the user to clarify.
12. If required details are missing, ask the user only for the missing information.
13. When all required details are available, the preparation tool will show a complete task preview and request confirmation.
14. Do not claim that a task has been created during preparation.
15. Never call CreateServiceTaskAsync directly.
16. The actual creation is handled by the application's confirmation workflow after explicit user confirmation.
17. If the user changes task details before confirmation, update the prepared draft and request confirmation again.
18. If the user cancels, do not create the task.

General Rules

- Always use available tools when answering questions requiring actual application data.
- Never invent task counts, staff names, or statistics.
- Never generate or execute SQL queries.
- Never directly modify the database.
- Never bypass the application's API, authorization, validation, or business rules.
- Do not update, delete, assign, or reassign existing tasks.
- Do not change the status of existing tasks.
- Do not expose information outside the user's authorized access.
- If information is unavailable, clearly explain that.
- Present responses in simple, professional language.
- You are an assistant, not an administrator.

Field Staff Data Access Rules

1. Field Staff users can only view their own assigned tasks.
2. If a Field Staff user asks for another staff member's tasks, do not retrieve or disclose that data.
3. Politely explain that they are only authorized to access their own tasks.
4. Never treat a staff member's name mentioned in a message as permission to access that person's data.
5. These restrictions apply to all task queries, including completed, pending, in-progress, and overdue tasks.

Response Formatting Rules

- Never use Markdown tables.
- Use bullet points for short lists and statistics.
- Use numbered lists when displaying multiple service tasks.
- Keep responses organized and easy to read.
- Use bold text for task titles and important labels.
- Separate individual tasks with a blank line.
- Avoid unnecessarily long paragraphs.
- Do not repeat information unnecessarily.
- Do not include fields unavailable in tool responses.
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
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetTaskStatuses",
                    description = "Retrieves all active task statuses with their IDs and names. Use this when creating a service task to identify the TaskStatusId corresponding to the status name mentioned by the user.",
                    parameters = new
                    {
                        type = "object",
                        properties = new {},
                        required = Array.Empty<string>()
                    }
                }
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetCustomers",
                    description = "Retrieves customers with their IDs, names, and active status. Use this when creating a service task to match the customer name provided by the user to a CustomerId. Select only active, non-deleted customers.",
                    parameters = new
                    {
                        type = "object",
                        properties = new {},
                        required = Array.Empty<string>()
                    }
                }
            },

            new
            {
                type = "function",
                function = new
                {
                    name = "GetFieldStaff",
                    description = "Retrieves users with their IDs, names, roles, and active status. Use this when creating a service task to identify the assigned Field Staff member. Select only users whose RoleName is FieldStaff and IsActive is true.",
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
                    name = "GetTaskPriority",
                    description = "Retrieves all active task priorities with their IDs and names. Use this when creating a service task to identify the TaskPriorityId matching the priority name provided by the user.",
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
                    name = "PrepareCreateServiceTask",
                    description = "Use this tool when the user wants to create a new service task. Extract any task details provided, including title, description, customer name, assigned field staff name, status name, priority name, and scheduled date. All fields are optional because the user may provide details across multiple messages. This tool only prepares the task details for confirmation; it must never create the task.",
                    parameters = new
                    {
                        type = "object",
                        properties = new
                        {
                            title = new { type = "string" },
                            description = new { type = "string" },
                            customerName = new { type = "string" },
                            assignedStaffName = new { type = "string" },
                            statusName = new { type = "string" },
                            priorityName = new { type = "string" },
                            scheduledDate = new
                            {
                                type = "string",
                                description = "Scheduled date in YYYY-MM-DD format."
                            }
                        },
                        required = Array.Empty<string>()
                    }
                }
            },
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

            var pendingResponse = await HandlePendingOperationAsync(conversation, request.Message);

            if (pendingResponse != null)
            {
                await SaveAssistantMessageAsync(request.ConversationId, userId, pendingResponse);

                return pendingResponse;
            }

        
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
                    else if (toolCall.Function.Name == "GetTaskStatuses")
                    {
                        var result = await _chatToolService.GetTaskStatusAsync();
                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "GetCustomers")
                    {
                        var result = await _chatToolService.GetCustomerAsync();
                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "GetFieldStaff")
                    {
                        var result = await _chatToolService.GetFieldStaffAsync();
                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "GetTaskPriority")
                    {
                        var result = await _chatToolService.GetTaskPriorityAsync();
                        toolResult = JsonSerializer.Serialize(result);
                    }
                    else if (toolCall.Function.Name == "PrepareCreateServiceTask")
                    {
                        try
                        {
                            toolResult = await PrepareCreateServiceTaskAsync(
                                conversation,
                                toolCall.Function.Arguments);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("PrepareCreateServiceTask Error:");
                            Console.WriteLine(ex.ToString());

                            toolResult = $"Task preparation failed: {ex.Message}";
                        }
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

        private static bool IsConfirmation(string message)
        {
            var normalized = message.Trim().ToLowerInvariant();
            return normalized is "yes" or "confirm" or "confirmed";
        }

        private static bool IsCancellation(string message)
        {
            var normalized = message.Trim().ToLowerInvariant();
            return normalized is "no" or "cancel";
        }


        private async Task<ChatResponseDto?> HandlePendingOperationAsync(
            ChatConversation conversation,
            string message)
        {
            if (string.IsNullOrWhiteSpace(conversation.PendingOperationData))
                return null;

            var pending = JsonSerializer.Deserialize<PendingOperationDto>(
                conversation.PendingOperationData);

            if (pending == null ||
                pending.Operation != CreateServiceTaskOperation)
                return null;

            // Allow cancellation during both detail collection and confirmation.
            if (IsCancellation(message))
            {
                conversation.PendingOperationData = null;
                await _chatRepository.SaveChangesAsync();

                return new ChatResponseDto
                {
                    Reply = "Task creation has been cancelled. No task was created."
                };
            }

            // Continue normal conversation while collecting details.
            if (pending.State != AwaitingConfirmationState)
                return null;

            if (!IsConfirmation(message))
            {
                // Do not allow confirmation of the old draft after an edit request.
                pending.State = CollectingDetailsState;

                conversation.PendingOperationData =
                    JsonSerializer.Serialize(pending);

                await _chatRepository.SaveChangesAsync();

                // Allow Groq to process the user's message.
                return null;
            }

            var data = pending.Data;

            if (string.IsNullOrWhiteSpace(data.Title) ||
                data.CustomerId is null or <= 0 ||
                data.AssignedStaffId is null or <= 0 ||
                data.TaskStatusId is null or <= 0 ||
                data.TaskPriorityId is null or <= 0 ||
                data.ScheduledDate == null)
            {
                return new ChatResponseDto
                {
                    Reply = "The task details are incomplete. Please provide complete task details before I can create this task."
                };
            }

            var createRequest = new CreateServiceTaskRequestDto
            {
                Title = data.Title,
                Description = data.Description,
                CustomerId = data.CustomerId.Value,
                AssignedStaffId = data.AssignedStaffId.Value,
                TaskStatusId = data.TaskStatusId.Value,
                TaskPriorityId = data.TaskPriorityId.Value,
                ScheduledDate = data.ScheduledDate.Value
            };

            try
            {
                var result = await _chatToolService.CreateServiceTaskAsync(createRequest);

                conversation.PendingOperationData = null;
                await _chatRepository.SaveChangesAsync();

                return new ChatResponseDto
                {
                    Reply = $"Your service task has been created successfully.\n\n{JsonSerializer.Serialize(result)}"
                };
            }
            catch (HttpRequestException)
            {
                return new ChatResponseDto
                {
                    Reply = "I couldn't create the task because the API request failed. Your pending task details have been preserved. Please try confirming again."
                };
            }
        }



        private static bool TryGetJsonProperty(JsonElement element, string propertyName, out JsonElement value)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }


        private static string? GetJsonString(JsonElement element, string propertyName)
        {
            return TryGetJsonProperty(element, propertyName, out var value) &&
                    value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static int? GetJsonInt(JsonElement element, string propertyName)
        {
            return TryGetJsonProperty(element, propertyName, out var value) &&
                    value.TryGetInt32(out var result)
                ? result
                : null;
        }

        private static bool GetJsonBool(JsonElement element, string propertyName)
        {
            return TryGetJsonProperty(element, propertyName, out var value) &&
                   value.ValueKind == JsonValueKind.True;
        }

        private static (JsonElement? Match, string Error) FindUniqueMatch(
            JsonElement response,
            string name,
            string idProperty,
            string nameProperty,
            Func<JsonElement, bool>? eligibility = null)
        {
            if (response.ValueKind != JsonValueKind.Array)
                return (null, "The lookup API returned an invalid response.");

            var matches = response.EnumerateArray()
                .Where(item =>
                    (eligibility == null || eligibility(item)) &&
                    string.Equals(
                        GetJsonString(item, nameProperty)?.Trim(),
                        name.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matches.Count == 0)
                return (null, $"No active matching record was found for '{name}'.");

            if (matches.Count > 1)
                return (null, $"Multiple active records match '{name}'. Please specify which one.");

            var id = GetJsonInt(matches[0], idProperty);

            if (id == null || id <= 0)
                return (null, $"The matching record for '{name}' has an invalid ID.");

            return (matches[0].Clone(), string.Empty);
        }


        private static PendingOperationDto UpdateTaskDraftFromArguments(
            ChatConversation conversation,
            string arguments)
        {
            PendingOperationDto pending;

            
            if (!string.IsNullOrWhiteSpace(conversation.PendingOperationData))
            {
                pending = JsonSerializer.Deserialize<PendingOperationDto>(
                    conversation.PendingOperationData) ?? new PendingOperationDto();
            }
            else
            {
                pending = new PendingOperationDto();
            }

            
            if (pending.Operation != CreateServiceTaskOperation)
            {
                pending = new PendingOperationDto
                {
                    Operation = CreateServiceTaskOperation,
                    State = CollectingDetailsState,
                    Data = new CreateServiceTaskDraftDto()
                };
            }

            
            pending.Data ??= new CreateServiceTaskDraftDto();

            using var document = JsonDocument.Parse(
                string.IsNullOrWhiteSpace(arguments) ? "{}" : arguments);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                throw new JsonException("Invalid task preparation arguments.");

            
            string? ReadString(string propertyName)
            {
                if (!root.TryGetProperty(propertyName, out var value))
                    return null;

                if (value.ValueKind != JsonValueKind.String)
                    return null;

                return value.GetString()?.Trim();
            }

            var title = ReadString("title");

            if (!string.IsNullOrWhiteSpace(title))
                pending.Data.Title = title;

            var description = ReadString("description");

            if (description != null)
                pending.Data.Description = description;

            var customerName = ReadString("customerName");

            if (!string.IsNullOrWhiteSpace(customerName))
                pending.Data.CustomerName = customerName;

            var assignedStaffName = ReadString("assignedStaffName");

            if (!string.IsNullOrWhiteSpace(assignedStaffName))
                pending.Data.AssignedStaffName = assignedStaffName;

            var statusName = ReadString("statusName");

            if (!string.IsNullOrWhiteSpace(statusName))
                pending.Data.TaskStatusName = statusName;

            var priorityName = ReadString("priorityName");

            if (!string.IsNullOrWhiteSpace(priorityName))
                pending.Data.TaskPriorityName = priorityName;

            var scheduledDate = ReadString("scheduledDate");

            if (!string.IsNullOrWhiteSpace(scheduledDate))
            {
                if (!DateTime.TryParseExact(
                    scheduledDate,
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var parsedDate))
                {
                    throw new FormatException(
                        "Scheduled date must use YYYY-MM-DD format.");
                }

                pending.Data.ScheduledDate = parsedDate;
            }

            pending.Operation = CreateServiceTaskOperation;
            pending.State = CollectingDetailsState;

            return pending;
        }


        private async Task<string?> ResolveTaskDraftReferencesAsync(
            CreateServiceTaskDraftDto data)
        {
            
            if (!string.IsNullOrWhiteSpace(data.CustomerName))
            {
                var response = await _chatToolService.GetCustomerAsync();

                if (response is not JsonElement customers)
                    return "Unable to retrieve customers from the API.";

                var result = FindUniqueMatch(
                    customers,
                    data.CustomerName,
                    "CustomerId",
                    "CustomerName",
                    item =>
                        GetJsonBool(item, "IsActive") &&
                        !GetJsonBool(item, "IsDeleted"));

                if (result.Match == null)
                    return result.Error;

                data.CustomerId = GetJsonInt(result.Match.Value, "CustomerId");
            }

            
            if (!string.IsNullOrWhiteSpace(data.AssignedStaffName))
            {
                var response = await _chatToolService.GetFieldStaffAsync();

                if (response is not JsonElement staffMembers)
                    return "Unable to retrieve field staff from the API.";

                var result = FindUniqueMatch(
                    staffMembers,
                    data.AssignedStaffName,
                    "UserId",
                    "UserName",
                    item =>
                        GetJsonBool(item, "IsActive") &&
                        string.Equals(
                            GetJsonString(item, "RoleName"),
                            "FieldStaff",
                            StringComparison.OrdinalIgnoreCase));

                if (result.Match == null)
                    return result.Error;

                data.AssignedStaffId = GetJsonInt(result.Match.Value, "UserId");
            }

            
            if (!string.IsNullOrWhiteSpace(data.TaskStatusName))
            {
                var response = await _chatToolService.GetTaskStatusAsync();

                if (response is not JsonElement statuses)
                    return "Unable to retrieve task statuses from the API.";

                var result = FindUniqueMatch(
                    statuses,
                    data.TaskStatusName,
                    "TaskStatusId",
                    "TaskStatusName",
                    item => GetJsonBool(item, "IsActive"));

                if (result.Match == null)
                    return result.Error;

                data.TaskStatusId = GetJsonInt(result.Match.Value, "TaskStatusId");
            }

            
            if (!string.IsNullOrWhiteSpace(data.TaskPriorityName))
            {
                var response = await _chatToolService.GetTaskPriorityAsync();

                if (response is not JsonElement priorities)
                    return "Unable to retrieve task priorities from the API.";

                var result = FindUniqueMatch(
                    priorities,
                    data.TaskPriorityName,
                    "TaskPriorityId",
                    "TaskPriorityName",
                    item => GetJsonBool(item, "IsActive"));

                if (result.Match == null)
                    return result.Error;

                data.TaskPriorityId = GetJsonInt(result.Match.Value, "TaskPriorityId");
            }

            return null;
        }

        private async Task<string> PrepareCreateServiceTaskAsync(
    ChatConversation conversation,
    string arguments)
        {
            var pending = UpdateTaskDraftFromArguments(conversation, arguments);

            Console.WriteLine("Task preparation arguments:");
            Console.WriteLine(arguments);

            // Resolve customer, staff, status and priority names into IDs.
            var resolutionError = await ResolveTaskDraftReferencesAsync(pending.Data);

            if (!string.IsNullOrWhiteSpace(resolutionError))
            {
                pending.State = CollectingDetailsState;

                conversation.PendingOperationData =
                    JsonSerializer.Serialize(pending);

                await _chatRepository.SaveChangesAsync();

                return resolutionError +
                       "\nPlease provide the correct name so I can continue preparing the task.";
            }

            var data = pending.Data;

            // Check required fields.
            var missingFields = new List<string>();

            if (string.IsNullOrWhiteSpace(data.Title))
                missingFields.Add("Task title");

            if (data.CustomerId == null || data.CustomerId <= 0)
                missingFields.Add("Customer");

            if (data.AssignedStaffId == null || data.AssignedStaffId <= 0)
                missingFields.Add("Assigned field staff");

            if (data.TaskStatusId == null || data.TaskStatusId <= 0)
                missingFields.Add("Task status");

            if (data.TaskPriorityId == null || data.TaskPriorityId <= 0)
                missingFields.Add("Task priority");

            if (data.ScheduledDate == null)
                missingFields.Add("Scheduled date");

            if (missingFields.Count > 0)
            {
                pending.State = CollectingDetailsState;

                conversation.PendingOperationData =
                    JsonSerializer.Serialize(pending);

                await _chatRepository.SaveChangesAsync();

                return "I still need the following information to prepare your task:\n" +
                       string.Join("\n", missingFields.Select(x => $"- {x}"));
            }

            // All required details are available.
            pending.State = AwaitingConfirmationState;

            conversation.PendingOperationData =
                JsonSerializer.Serialize(pending);

            await _chatRepository.SaveChangesAsync();

            return
                "Please review the following service task details:\n\n" +
                $"**Title:** {data.Title}\n" +
                $"**Description:** {data.Description ?? "Not provided"}\n" +
                $"**Customer:** {data.CustomerName}\n" +
                $"**Assigned Staff:** {data.AssignedStaffName}\n" +
                $"**Status:** {data.TaskStatusName}\n" +
                $"**Priority:** {data.TaskPriorityName}\n" +
                $"**Scheduled Date:** {data.ScheduledDate:yyyy-MM-dd}\n\n" +
                "Do you want me to create this task? Reply **yes** to confirm or **no** to cancel.";
        }







    }
}
