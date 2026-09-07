using Iam.Plugin.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Http;
using Microsoft.OpenApi;
using Serilog;
using starter.api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add container configuration (K8s secret volume mount)
builder.Configuration.AddJsonFile("/app/settings/custom.json", optional: true, reloadOnChange: false);
builder.Configuration.AddEnvironmentVariables();

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .Enrich.WithProperty("AppName", System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "starter.api")
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter: Bearer {your JWT token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, document)] = []
    });
});

// Configure Database
builder.Services.AddDbContextPool<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
           .UseSnakeCaseNamingConvention()
);

// SSL bypass — demo server memakai HTTPS dengan partial chain;
// filter ini menggantikan primary handler di semua HttpClient agar tidak gagal validasi.
builder.Services.AddTransient<IHttpMessageHandlerBuilderFilter, IamSslBypassFilter>();

// Configure Kemenkeu IAM
builder.AddKemenkeuIam();

// Configure Authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.Authority = builder.Configuration["JWT:Authority"];
        options.Audience = builder.Configuration["JWT:Audience"];
        options.RequireHttpsMetadata = false;
    });

builder.Services.AddAuthorization();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

// Register application services
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

// Add health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Starter API v1");
    });
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
}

// Handle client-disconnects gracefully — prevents OperationCanceledException from being logged as 500
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
        context.Response.StatusCode = 499; // Client Closed Request
    }
});

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
app.UseCors("AllowAll");
app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        var username = httpContext.User?.Identity?.Name;
        if (!string.IsNullOrEmpty(username))
        {
            diagnosticContext.Set("UserName", username);
        }
    };
});
app.UseKemenkeuIam();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/healthz");

try
{
    await DbSeeder.SeedAsync(app);
}
catch (Exception ex)
{
    Log.Error(ex, "An error occurred while migrating or seeding the database on startup.");
}

// Provision IAM routes — enable via IAM:ProvisionOnStartup in config
if (app.Configuration.GetValue<bool>("IAM:ProvisionOnStartup"))
{
    try
    {
        await app.ProvisionKemenkeuIam();
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "Failed to provision Kemenkeu IAM on startup. The application will continue running.");
    }
}

app.Run();
