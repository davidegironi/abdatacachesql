#if NETFRAMEWORK
using System.ServiceProcess;
#else
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Diagnostics;
#endif

namespace AB.DataCache.SQL.Service
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main(string[] args)
        {
#if NETFRAMEWORK
            if (System.Environment.UserInteractive)
                AB.Service.ABServiceConsole.ConsoleApp(args, System.Reflection.Assembly.GetExecutingAssembly().Location, new ServiceMain());

            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new ServiceMain()
            };
            ServiceBase.Run(ServicesToRun);
#else
            using (var host = Host.CreateDefaultBuilder(args)
                .UseWindowsService()
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddSingleton<ServiceWorker>();
                    services.AddHostedService(provider => provider.GetRequiredService<ServiceWorker>());
                })
                .Build())
            {
                if (Environment.UserInteractive)
                {
                    using (var process = Process.GetCurrentProcess())
                    {
                        AB.Service.ABServiceConsole.ConsoleApp(args, process.MainModule.FileName, host.Services.GetRequiredService<ServiceWorker>());
                    }
                    return;
                }

                host.Run();
            }
#endif
        }
    }
}
