using FieldStaff.Application.Features;
using FieldStaff.Application.Features.Analytics;
using FieldStaff.Application.Features.Analytics.Interfaces;
using FieldStaff.Application.Features.Auth;
using FieldStaff.Application.Features.Auth.Interfaces;
using FieldStaff.Application.Features.Authorization;
using FieldStaff.Application.Features.Authorization.Interfaces;
using FieldStaff.Application.Features.Authorization.Services;
using FieldStaff.Application.Features.Chat;
using FieldStaff.Application.Features.Chat.Interfaces;
using FieldStaff.Application.Features.Customers;
using FieldStaff.Application.Features.Customers.Interfaces;
using FieldStaff.Application.Features.Customers.Services;
using FieldStaff.Application.Features.Dashboard;
using FieldStaff.Application.Features.Dashboard.Interfaces;
using FieldStaff.Application.Features.KnowledgeBase;
using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using FieldStaff.Application.Features.Menus;
using FieldStaff.Application.Features.Menus.Interfaces;
using FieldStaff.Application.Features.Permissions;
using FieldStaff.Application.Features.Permissions.Interfaces;
using FieldStaff.Application.Features.RoleMenus;
using FieldStaff.Application.Features.RoleMenus.Interfaces;
using FieldStaff.Application.Features.RolePermissions;
using FieldStaff.Application.Features.RolePermissions.Interfaces;
using FieldStaff.Application.Features.Roles;
using FieldStaff.Application.Features.Roles.Interfaces;
using FieldStaff.Application.Features.ServiceTasks;
using FieldStaff.Application.Features.ServiceTasks.Interfaces;
using FieldStaff.Application.Features.TaskAssignmentHistories;
using FieldStaff.Application.Features.TaskAssignmentHistories.Interfaces;
using FieldStaff.Application.Features.TaskPriorities;
using FieldStaff.Application.Features.TaskPriorities.Interfaces;
using FieldStaff.Application.Features.TaskStatuses;
using FieldStaff.Application.Features.TaskStatuses.Interfaces;
using FieldStaff.Application.Features.TaskStatusHistories;
using FieldStaff.Application.Features.TaskStatusHistories.Interfaces;
using FieldStaff.Application.Features.UserPermissions;
using FieldStaff.Application.Features.UserPermissions.Interfaces;
using FieldStaff.Application.Features.UserPermissions.Services;
using FieldStaff.Application.Features.Users;
using FieldStaff.Application.Features.Users.Interfaces;
using FieldStaff.Application.Services;
using FieldStaff.Infrastructure.ExternalServices.Groq;
using FieldStaff.Infrastructure.ExternalServices.Ollama;
using FieldStaff.Infrastructure.Persistence;
using FieldStaff.Infrastructure.Persistence.Repositories;
using FieldStaff.Infrastructure.Repositories;
using FieldStaff.Infrastructure.Services;
using FieldStaff.Infrastructure.ExternalServices.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qdrant.Client;

namespace FieldStaff.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
           
         

            
            services.AddDbContext<FieldStaffDbContext>((sp, options) =>
            {
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection")
                );

            });

            services.AddHttpClient<IEmbeddingService, EmbeddingService>(client =>
            {
                client.BaseAddress = new Uri("http://localhost:11434");
            });


            services.AddSingleton(sp =>
            {
                var endpoint = configuration["Qdrant:Endpoint"];
                var apiKey = configuration["Qdrant:ApiKey"];

                if (string.IsNullOrWhiteSpace(endpoint) ||
                    string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new InvalidOperationException(
                        "Qdrant configuration is missing.");
                }

                var uri = new Uri(endpoint);

                return new QdrantClient(
                    host: uri.Host,
                    port: 6334,
                    https: true,
                    apiKey: apiKey
                );
            });

            services.AddScoped<IAuthRepository, AuthRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ITaskPriorityRepository, TaskPriorityRepository>();
            services.AddScoped<ITaskStatusRepository, TaskStatusRepository>();
            services.AddScoped<IMenuRepository, MenuRepository>();
            services.AddScoped<IPermissionRepository, PermissionRepository>();
            services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            services.AddScoped<IUserPermissionRepository, UserPermissionRepository>();
            services.AddScoped<IRoleMenuRepository, RoleMenuRepository>();
            services.AddScoped<IPermissionAuthorizationRepository, PermissionAuthorizationRepository>();
            services.AddScoped<ICustomerRepository, CustomerRepository>();
            services.AddScoped<IServiceTaskRepository, ServiceTaskRepository>();
            services.AddScoped<ITaskStatusHistoryRepository, TaskStatusHistoryRepository>();
            services.AddScoped<ITaskAssignmentHistoryRepository, TaskAssignmentHistoryRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IChatRepository, ChatRepository>();
            services.AddScoped<IDocumentRepository, KnowledgeBaseRepository>();







            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ITaskPriorityService, TaskPriorityService>();
            services.AddScoped<ITaskStatusService, TaskStatusService>();
            services.AddScoped<IMenuService, MenuService>();
            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<IRolePermissionService, RolePermissionService>();
            services.AddScoped<IUserPermissionService, UserPermissionService>();
            services.AddScoped<IRoleMenuService, RoleMenuService>();
            services.AddScoped<IPermissionAuthorizationService, PermissionAuthorizationService>();
            services.AddScoped<IServiceTaskService, ServiceTaskService>();
            services.AddScoped<ITaskStatusHistoryService, TaskStatusHistoryService>();
            services.AddScoped<ITaskAssignmentHistoryService, TaskAssignmentHistoryService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IChatService, ChatService>();
            services.AddScoped<IAnalyticsService, AnalyticsService>();
            services.AddScoped<ITextExtractionService, TextExtractionService>();
            services.AddScoped<ITextChunkingService, TextChunkingService>();
            services.AddScoped<IVectorSearchService, QdrantVectorSearchService>();
            services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
            services.AddHttpClient<IGroqChatClient, GroqChatClient>();
            //services.AddScoped<ChatToolService>();
            services.AddHttpContextAccessor();

            services.AddHttpClient<HttpChatToolService>((sp, client) =>
            {
                var config = sp.GetRequiredService<IConfiguration>();
                var baseUrl = config["InternalApi:BaseUrl"];

                if (string.IsNullOrWhiteSpace(baseUrl))
                    throw new InvalidOperationException("Internal API base URL is not configured.");

                if (!baseUrl.EndsWith("/"))
                    baseUrl += "/";

                client.BaseAddress = new Uri(baseUrl);
            });

            services.AddScoped<IChatToolService>(sp =>
                sp.GetRequiredService<HttpChatToolService>());





            services.AddScoped<IJwtService, JwtService>();

            return services;
        }
    }
}