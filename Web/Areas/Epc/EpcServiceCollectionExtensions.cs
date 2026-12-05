using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Business.Hazop;
using BiogasApp.Epc.Business.Resolvers;
using BiogasApp.Epc.Business.Services;
using BiogasApp.Epc.Database.Context;
using BiogasApp.Epc.Engine.Abstractions;
using BiogasApp.Epc.Repositories.Contracts;
using BiogasApp.Epc.Repositories.Repositories;
using BiogasApp.Epc.RulePacks.Etp;
using BiogasApp.Epc.RulePacks.Stp;
using BiogasApp.Epc.RulePacks.Zld;
using Microsoft.EntityFrameworkCore;

namespace Web.Areas.Epc;

public static class EpcServiceCollectionExtensions
{
    public static IServiceCollection AddEpc(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options
                .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36)))
                .UseSnakeCaseNamingConvention());

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IPidRepository, PidRepository>();
        services.AddScoped<IEpcHazopRepository, EpcHazopRepository>();
        services.AddScoped<IEnquiryRepository, EnquiryRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProposalRepository, ProposalRepository>();
        services.AddScoped<IDesignRuleRepository, DesignRuleRepository>();
        services.AddScoped<IRateCardRepository, RateCardRepository>();
        services.AddScoped<IDesignBasisLoader, DesignBasisLoader>();

        services.AddSingleton<IPlantRulePack, EtpRulePack>();
        services.AddSingleton<IPlantRulePack, StpRulePack>();
        services.AddSingleton<IPlantRulePack, ZldRulePack>();
        services.AddSingleton<RulePackResolver>();
        services.AddScoped<IEpcHazopService, EpcHazopService>();

        services.AddScoped<IEnquiryService, EnquiryService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProposalService, ProposalService>();

        return services;
    }
}
