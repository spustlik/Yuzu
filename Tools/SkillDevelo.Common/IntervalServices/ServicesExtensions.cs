using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;

namespace SkillDevelo.Common.IntervalServices
{
    public static class ServicesExtensions
    {
        public static IServiceCollection AddHostedServiceWithInterface<SVC, INT>(
            this IServiceCollection services
            ) where SVC : class, INT, IHostedService where INT : class
        {
            services.AddSingleton<SVC>();
            services.AddHostedService<SVC>((sp) => sp.GetRequiredService<SVC>());
            services.AddSingleton<INT>((sp) => sp.GetRequiredService<SVC>());
            return services;
        }
    }
}
