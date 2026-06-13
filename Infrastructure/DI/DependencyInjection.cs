using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.Abstractions.Services.Auth;
using SortSchedule.Application.DTOs.Auth;
using SortSchedule.Application.DTOs.User;
using SortSchedule.Application.Options;
using SortSchedule.Application.Services;
using SortSchedule.Application.Abstractions.Services.User;
using SortSchedule.Application.Validators;
using SortSchedule.Infrastructure.Auth;
using SortSchedule.Infrastructure.BackgroundJobs;
using SortSchedule.Infrastructure.Persistence;
using SortSchedule.Infrastructure.Persistence.Repositories;
using SortSchedule.Infrastructure.Persistence.Seeders;
using SortSchedule.Infrastructure.Repositories;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using SortSchedule.Application.Abstractions;

namespace SortSchedule.Infrastructure.DI;

public static class DependencyInjection
{
    public static IServiceCollection AddScheduleServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TabuSearchOptions>(configuration.GetSection("TabuSearch"));

        services.AddScoped<IScheduleScenarioRepository, ScheduleRepository>();

        // Master data repositories
        services.AddScoped<IFacultyRepository, FacultyRepository>();
        services.AddScoped<IMajorRepository, MajorRepository>();
        services.AddScoped<ITeacherRepository, TeacherRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<ITimeSlotRepository, TimeSlotRepository>();
        services.AddScoped<IStudentGroupRepository, StudentGroupRepository>();
        services.AddScoped<ICourseSectionRepository, CourseSectionRepository>();
        services.AddScoped<IAvailableWindowRepository, AvailableWindowRepository>();
        services.AddScoped<ILecturerConstraintRepository, LecturerConstraintRepository>();
        services.AddScoped<ICurriculumEntryRepository, CurriculumEntryRepository>();

        services.AddSingleton<IScheduleScorer, ScheduleScorer>();
        services.AddSingleton<IConflictReporter, ConflictReporter>();
        services.AddTransient<IInputValidator, InputValidator>();
        services.AddTransient<GraphColoringSolver>();
        services.AddTransient<IIncrementalScorer, IncrementalScorer>();
        services.AddTransient<IScheduleOrchestrator>(sp => new ScheduleOrchestrator(
            sp.GetRequiredService<GraphColoringSolver>(),
            sp.GetRequiredService<IOptions<TabuSearchOptions>>().Value,
            sp.GetRequiredService<IScheduleScorer>(),
            sp.GetRequiredService<IScheduleScenarioRepository>(),
            sp.GetRequiredService<IScheduleSessionStore>(),
            sp.GetRequiredService<IInputValidator>(),
            sp.GetRequiredService<IConflictReporter>(),
            sp.GetRequiredService<IIncrementalScorer>()));

        // Sprint 3: Background Job Queue
        services.AddSingleton(_ => System.Threading.Channels.Channel.CreateBounded<BackgroundJobs.SolverJobRequest>(
            new System.Threading.Channels.BoundedChannelOptions(100)
            {
                FullMode = System.Threading.Channels.BoundedChannelFullMode.Wait,
                SingleReader = true
            }));
        services.AddSingleton<BackgroundJobs.SolverJobService>();
        services.AddSingleton<ISolverJobService>(sp => sp.GetRequiredService<BackgroundJobs.SolverJobService>());
        services.AddSingleton<IScheduleSessionStore, BackgroundJobs.InMemoryScheduleSessionStore>();
        services.AddHostedService<BackgroundJobs.ScheduleSolverJob>();

        return services;
    }

    public static IServiceCollection AddAuthServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IDbSeeder, DbSeeder>();

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();

        services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RefreshTokenRequest>, RefreshTokenRequestValidator>();

        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        return services;
    }
}
