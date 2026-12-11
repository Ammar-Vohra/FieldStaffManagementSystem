using System.Net.Http.Headers;
using System.Text.Json;
using System.Net;
using DocumentFormat.OpenXml.Wordprocessing;
using FieldStaff.Application.Features.Analytics.DTOs;
using FieldStaff.Application.Features.Chat;
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Chat.Interfaces;
using Microsoft.AspNetCore.Http;
using FieldStaff.Application.Features.ServiceTasks.DTOs;

namespace FieldStaff.Infrastructure.ExternalServices.Chat
{
    public class HttpChatToolService : IChatToolService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        //private readonly ChatToolService _chatToolService;

        public HttpChatToolService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
            //_chatToolService = chatToolService;
        }

        public async Task<object?> GetDashboardSummaryAsync(int roleId, int userId)
        {
            var authorizationHeader = _httpContextAccessor
                .HttpContext?
                .Request.Headers.Authorization
                .ToString();

            if (string.IsNullOrWhiteSpace(authorizationHeader))
                throw new UnauthorizedAccessException("Authentication token was not found.");

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "api/Dashboard/summary");

            request.Headers.Authorization = AuthenticationHeaderValue.Parse(authorizationHeader);

            using var response = await _httpClient.SendAsync(request);

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(
                    $"Dashboard API request failed. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {response.Content}",
                    null,
                    response.StatusCode);

            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }


        public async Task<object?> GetOverdueTasksAsync(
            int roleId,
            int userId)
        {
           
            using var statusRequest = CreateAuthorizedRequest(
                HttpMethod.Get,
                "api/TaskStatus/all");

            using var statusResponse =
                await _httpClient.SendAsync(statusRequest);

            var statusContent =
                await statusResponse.Content.ReadAsStringAsync();

            if (!statusResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve task statuses. " +
                    $"Status: {(int)statusResponse.StatusCode}. " +
                    $"Response: {statusContent}");
            }

            
            using var statusDocument =
                JsonDocument.Parse(statusContent);

            var overdueStatus = statusDocument.RootElement
                .EnumerateArray()
                .FirstOrDefault(status =>
                    status.TryGetProperty(
                        "taskStatusCode", out var code) &&
                    code.GetString() == "OVERDUE");

            if (overdueStatus.ValueKind == JsonValueKind.Undefined)
            {
                return new
                {
                    Message = "Overdue status was not found."
                };
            }

            var overdueStatusId = overdueStatus
                .GetProperty("taskStatusId")
                .GetInt32();

            
            var query =
                $"?PageNumber=1" +
                $"&PageSize=100" +
                $"&TaskStatusId={overdueStatusId}" +
                $"&IsActive=true" +
                $"&SortBy=scheduleddate" +
                $"&SortDirection=asc";

            
            using var allTasksRequest = CreateAuthorizedRequest(
                HttpMethod.Get,
                $"api/ServiceTask{query}");

            using var allTasksResponse =
                await _httpClient.SendAsync(allTasksRequest);

            if (allTasksResponse.IsSuccessStatusCode)
            {
                var content =
                    await allTasksResponse.Content.ReadAsStringAsync();

                return JsonDocument.Parse(content).RootElement.Clone();
            }


            if (allTasksResponse.StatusCode ==
                System.Net.HttpStatusCode.Forbidden)
            {
                using var myTasksRequest = CreateAuthorizedRequest(
                    HttpMethod.Get,
                    $"api/ServiceTask/MyTasks{query}");

                using var myTasksResponse =
                    await _httpClient.SendAsync(myTasksRequest);

                var myTasksContent =
                    await myTasksResponse.Content.ReadAsStringAsync();

                if (!myTasksResponse.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(
                        $"Unable to retrieve assigned overdue tasks. " +
                        $"Status: {(int)myTasksResponse.StatusCode}. " +
                        $"Response: {myTasksContent}");
                }

                return JsonDocument.Parse(myTasksContent)
                    .RootElement.Clone();
            }

            var errorContent =
                await allTasksResponse.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"Unable to retrieve overdue tasks. " +
                $"Status: {(int)allTasksResponse.StatusCode}. " +
                $"Response: {errorContent}");
        }




        public async Task<object?> GetServiceTaskAsync(
            int roleId, int userId, string? search)
        {
            var queryParameters = new List<string>
                {
                    "PageNumber=1",
                    "PageSize=100",
                    "IsActive=true",
                    "SortBy=scheduleddate",
                    "SortDirection=asc"
                };

            if (!string.IsNullOrWhiteSpace(search))
            {
                queryParameters.Add(
                    $"Search={Uri.EscapeDataString(search)}");
            }

            var query = "?" + string.Join("&", queryParameters);

            using var request = CreateAuthorizedRequest(
                HttpMethod.Get,
                $"api/ServiceTask{query}");

            using var response = await _httpClient.SendAsync(request);

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve service tasks. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            using var document = JsonDocument.Parse(responseContent);

            return document.RootElement.Clone();
        }


        public async Task<object?> GetStaffWorkloadAsync(int roleId, int userId)
        {
            using var userRequest = CreateAuthorizedRequest(
                HttpMethod.Get,
                "api/User/all");

            using var userResponse = await _httpClient.SendAsync(userRequest);

            var userContent = await userResponse.Content.ReadAsStringAsync();

            if (!userResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve users. " +
                    $"Status: {(int)userResponse.StatusCode}. " +
                    $"Response: {userContent}");
            }

            using var userDocument = JsonDocument.Parse(userContent);

            var allUsers = userDocument.RootElement.EnumerateArray().ToList();

            var currentUser = allUsers.FirstOrDefault(u =>
                u.GetProperty("userId").GetInt32() == userId);

            if (currentUser.ValueKind == JsonValueKind.Undefined)
                throw new UnauthorizedAccessException("User is not authorized.");

            var currentRoleName = currentUser.GetProperty("roleName").GetString();

            if (!currentUser.GetProperty("isActive").GetBoolean())
                throw new UnauthorizedAccessException("User is not authorized.");

            var isFieldStaff = string.Equals(
                currentRoleName, "FieldStaff", StringComparison.OrdinalIgnoreCase);

            var isAdminOrSupervisor =
                string.Equals(
                    currentRoleName, "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    currentRoleName, "Supervisor", StringComparison.OrdinalIgnoreCase);

            if (!isFieldStaff && !isAdminOrSupervisor)
                throw new UnauthorizedAccessException("Unknow user role.");

            var staffUsers = allUsers
                .Where(u =>
                    u.GetProperty("isActive").GetBoolean() &&
                    string.Equals(
                        currentRoleName, "FieldStaff", StringComparison.OrdinalIgnoreCase))
                .Select(u => new
                {
                    UserId = u.GetProperty("userId").GetInt32(),
                    UserName = u.GetProperty("userName").GetString()
                }).ToList();

            var endpoint = isFieldStaff
                        ? "api/ServiceTask/MyTasks?PageNumber=1&PageSize=100&IsActive=true"
                        : "api/ServiceTask?PageNumber=1&PageSize=100&IsActive=true";

            using var taskRequest = CreateAuthorizedRequest(
                HttpMethod.Get,
                endpoint);

            using var taskResponse = await _httpClient.SendAsync(taskRequest);

            var taskContent = await taskResponse.Content.ReadAsStringAsync();

            if (!taskResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve tasks. " +
                    $"Status: {(int)taskResponse.StatusCode}. " +
                    $"Response: {taskContent}");
            }

            using var taskDocument = JsonDocument.Parse(taskContent);

            var tasks = taskDocument.RootElement.GetProperty("data").EnumerateArray().ToList();

            if (isFieldStaff)
            {
                return CalculateWorkload(
                    userId,
                    currentUser.GetProperty("userName").GetString(),
                    tasks);
            }

            var workload = staffUsers.Select(staff =>
                CalculateWorkload(
                    staff.UserId,
                    staff.UserName,
                    tasks))
                .ToList();

            return workload;

        }

        public async Task<TaskStatusAnalyticsResponseDto> GetTaskAnalyticsAsync(
            int roleId, int userId)
        {
            using var request = CreateAuthorizedRequest(
                HttpMethod.Get,
                "api/Analytics/task-analytics");

            using var response = await _httpClient.SendAsync(request);

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve task analytics. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            var result = JsonSerializer.Deserialize<TaskStatusAnalyticsResponseDto>(
                responseContent,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            return result ?? throw new InvalidOperationException(
                "Task analytics response was empty.");
        }


        public async Task<List<StaffAnalyticsDto>> GetStaffAnalyticsAsync(
            int roleId,
            int userId)
        {
            using var request = CreateAuthorizedRequest(
                HttpMethod.Get,
                "api/Analytics/staff-analytics");

            using var response = await _httpClient.SendAsync(request);

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve staff analytics. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            var result = JsonSerializer.Deserialize<List<StaffAnalyticsDto>>(
                responseContent,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            return result ?? new List<StaffAnalyticsDto>();
        }

        public async Task<object?> GetTaskStatusAsync()
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Get,"api/TaskStatus/all");
            using var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve task statuses. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            return JsonSerializer.Deserialize<JsonElement>(responseContent);


        }


        public async Task<object?> GetCustomerAsync()
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/Customers/all");
            using var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve customers. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }


        public async Task<object?> GetFieldStaffAsync()
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/User/all");
            using var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve users. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }

        public async Task<object?> GetTaskPriorityAsync()
        {
            using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/TaskPriority/all");
            using var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to retrieve task priorities. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }


        public async Task<object?> CreateServiceTaskAsync(CreateServiceTaskRequestDto request)
        {
            using var httpRequest = CreateAuthorizedRequest(HttpMethod.Post, "api/ServiceTask");
            
            httpRequest.Content = new StringContent(
                JsonSerializer.Serialize(request),
                System.Text.Encoding.UTF8,
                "application/json");

            using var response = await _httpClient.SendAsync(httpRequest);

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Unable to create service task. " +
                    $"Status: {(int)response.StatusCode}. " +
                    $"Response: {responseContent}");
            }

            return JsonSerializer.Deserialize<JsonElement>(responseContent);

        }















        private StaffWorkloadResponseDto CalculateWorkload(int staffId, string staffName, List<JsonElement> tasks)
        {
            var staffTasks = tasks
                .Where(t =>
                    t.GetProperty("assignedStaffId").GetInt32() == staffId)
                .ToList();

            int CountByStatus(string status)
            {
                return staffTasks.Count(t =>
                    string.Equals(
                        t.GetProperty("taskStatusName").GetString(),
                        status,
                        StringComparison.OrdinalIgnoreCase));
            }

            return new StaffWorkloadResponseDto
            {
                StaffId = staffId,
                StaffName = staffName,
                TotalTasks = staffTasks.Count,
                PendingTasks = CountByStatus("Pending"),
                InProgressTasks = CountByStatus("In Progress"),
                OverdueTasks = CountByStatus("Overdue"),
                CompletedTasks = CountByStatus("Completed")
            };
        }





        private HttpRequestMessage CreateAuthorizedRequest(
            HttpMethod method,
            string endpoint)
        {
            var authorizationHeader = _httpContextAccessor
                .HttpContext?
                .Request.Headers.Authorization
                .ToString();

            if (string.IsNullOrWhiteSpace(authorizationHeader))
            {
                throw new UnauthorizedAccessException(
                    "Authentication token was not found.");
            }

            var request = new HttpRequestMessage(method, endpoint);

            request.Headers.Authorization =
                AuthenticationHeaderValue.Parse(authorizationHeader);

            return request;
        }


    }


}
