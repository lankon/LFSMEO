using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

using ProbeTester.Base;
using ProbeTester.Series.VFP.UI;

namespace ProbeTester.Series.VFP
{
    public static class VFPAssemble
    {
        public static IServiceCollection AddVFPServices(this IServiceCollection services)
        {
            services.AddSingleton<IF_AxisPosTable, F_AxisPosTable_VFP>();

            services.AddTransient<ISeriesTaskFactory, VFPTaskFactory>();


            return services;
        }
    }
}
