using Identity.Application.Contracts;
using Identity.Domain;
using Identity.Infrastructure.DotNETIdentity;
using Identity.Infrastructure.Persistence;
using BuildingBlocks.ApplicationPorts.Messaging;
using BuildingBlocks.Infrastructure.Messaging.Wolverine;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace Identity.Infrastructure
{
    public static class InfrastructureExtensions
    {
        extension(IServiceCollection services)
        {

            public IServiceCollection AddUserIdentityInfrastructure(string connectionString)
            {

                services.AddDbContextWithWolverineIntegration<IdentityDbContext>(options =>
                {
                    options.UseSqlServer(connectionString);
                });

                services.AddScoped<IOutbox, WolverineDbContextOutbox<IdentityDbContext>>();

                services.AddIdentityCore<DotNETApplicationUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.SignIn.RequireConfirmedEmail = true;
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = false;
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<IdentityDbContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders();




                services.AddScoped<IPlatformUserDirectory, HivifyUsersDirectory>();
                services.AddSingleton<IEmailSender<DotNETApplicationUser>, IdentityNoOpEmailSender>();
                services.AddScoped<IUserClaimsPrincipalFactory<DotNETApplicationUser>, HivifyClaimsPrincipalFactory>();
                services.AddScoped<IUserSignInRefresher, UserSignInRefresher>();


                return services;
            }
        }
    }
}
