using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Installers;
using QuanLyThieuNhi.Middleware;
using QuanLyThieuNhi.Models.Requests;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Persistence.Seed;
using QuanLyThieuNhi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.InstallServicesInAssembly(builder.Configuration);
builder.Services.AddGiaoLyVienAuthorization();
AndroidBearer.Register(builder.Services);
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddScoped<CheckInOpsAccess>();
builder.Services.AddScoped<CheckInOpsAntiforgery>();
builder.Services.AddScoped<CheckInScheduleTick>();
if (builder.Configuration.GetValue<bool>("CheckInSchedule:Enabled"))
    builder.Services.AddHostedService<CheckInScheduleWorker>();
builder.Services.AddAuthorization(options => options.AddPolicy(CheckInOpsAccess.CookiePolicy, policy => policy
    .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme).RequireAuthenticatedUser()));
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var checkInWebEndpoint = context.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>()
                .Any(authorize => authorize.Policy == CheckInOpsAccess.CookiePolicy);
            if (context.HttpContext.Request.Path.StartsWithSegments("/api/v1") ||
                context.HttpContext.Request.Path.StartsWithSegments("/api/checkin-ops") || checkInWebEndpoint)
            {
                var message = context.ModelState.Values.SelectMany(value => value.Errors)
                    .Select(error => error.ErrorMessage).FirstOrDefault() ?? "Dữ liệu không hợp lệ.";
                return new BadRequestObjectResult(new { title = "Dữ liệu không hợp lệ", code = "VALIDATION_ERROR", message });
            }

            var errors = context.ModelState
                .SelectMany(entry => entry.Value!.Errors)
                .Select(error => new ApiResultError(
                    ApiResultErrorCodes.ModelValidation,
                    error.Exception is null && !string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? error.ErrorMessage
                        : "Dữ liệu gửi lên không hợp lệ."))
                .ToArray();

            return new BadRequestObjectResult(ApiResult<object>.Failure(errors));
        };
    });
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddOperationTransformer((operation, context, _) =>
{
    var isExcelTemplateParameter = context.Description.ParameterDescriptions.Any(parameter =>
        parameter.Name == "templateId" && parameter.ModelMetadata?.ContainerType is { } requestType &&
        typeof(ExcelTemplateRequest).IsAssignableFrom(requestType));
    if (isExcelTemplateParameter && operation.Parameters?.FirstOrDefault(parameter => parameter.Name == "templateId") is Microsoft.OpenApi.OpenApiParameter template)
        template.Required = true;
    return Task.CompletedTask;
}));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}



if (app.Configuration.GetValue<bool>("AuthorizationSeed:Enabled"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
    await AuthorizationSeeder.SeedAsync(context, roleManager);
}

if (app.Configuration.GetValue<bool>("BootstrapAdmin:Enabled"))
{
    var userName = app.Configuration["BootstrapAdmin:UserName"]
        ?? throw new InvalidOperationException("Thiếu BootstrapAdmin:UserName.");

    var password = app.Configuration["BootstrapAdmin:Password"]
        ?? throw new InvalidOperationException("Thiếu BootstrapAdmin:Password.");

    await using var scope = app.Services.CreateAsyncScope();
    var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();

    await seeder.CreateFirstAdminAsync(userName, password);
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
