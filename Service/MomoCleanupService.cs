using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Service
{
    public class MomoCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        public MomoCleanupService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<K21CNT2_NguyenHaiDang_2110900067_DATNContext>(); 

                    var expiredTime = DateTime.Now.AddMinutes(-5);
                    var expiredPayments = dbContext.MomoPays
                        .Where(x => !x.IsApproved && x.CreatedAt <= expiredTime)
                        .ToList();

                    if (expiredPayments.Any())
                    {
                        dbContext.MomoPays.RemoveRange(expiredPayments);
                        await dbContext.SaveChangesAsync();
                    }
                }


                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}
