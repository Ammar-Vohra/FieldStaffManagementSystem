

using FieldStaff.API.Authorization.Handlers;
using FieldStaff.API.Authorization.Providers;
using FieldStaff.API.BackgroundServices;
using FieldStaff.API.Middleware;
using FieldStaff.Application;
using FieldStaff.Application.Common.Interfaces;
using FieldStaff.Infrastructure;
using FieldStaff.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    x => x.Key,
                    x => x.Value!.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage)
                            ? "Invalid value."
                            : e.ErrorMessage)
                        .ToArray()
                );

            var response = new
            {
                success = false,
                message = "Please check the information you entered.",
                errorCode = "VALIDATION_ERROR",
                errors
            };

            return new BadRequestObjectResult(response);
        };
    });

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddHostedService<OverdueTaskBackgroundService>();
builder.Services.AddHttpClient();



var jwtSettings = builder.Configuration.GetSection("JwtSettings");

var secretKey = jwtSettings["SecretKey"]
    ?? throw new InvalidOperationException("JWT SecretKey is missing.");

var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = issuer,
        ValidAudience = audience,

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(secretKey)
        ),

        ClockSkew = TimeSpan.Zero
    };
});


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Field Staff Tracking System", Version = "v1" });


    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },


            new string[] {}

        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;

    var (message, errorCode) = response.StatusCode switch
    {
        400 => ("Your request contains invalid information.", "BAD_REQUEST"),
        401 => ("Please log in to access this resource.", "UNAUTHORIZED"),
        403 => ("You don't have permission to perform this action.", "FORBIDDEN"),
        404 => ("The requested resource could not be found.", "NOT_FOUND"),
        405 => ("This request method is not supported.", "METHOD_NOT_ALLOWED"),
        415 => ("The request format is not supported.", "UNSUPPORTED_MEDIA_TYPE"),
        429 => ("Too many requests. Please try again later.", "TOO_MANY_REQUESTS"),
        _ => ("The request could not be completed.", "HTTP_ERROR")
    };

    var errorResponse = new
    {
        success = false,
        message,
        errorCode,
        statusCode = response.StatusCode,
        traceId = context.HttpContext.TraceIdentifier
    };

    response.ContentType = "application/json";

    await response.WriteAsJsonAsync(errorResponse);
});

app.UseHttpsRedirection();

app.UseHttpsRedirection();

app.UseCors("AllowReact");

app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();

app.Run();
