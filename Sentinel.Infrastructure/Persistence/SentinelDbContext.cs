using Microsoft.EntityFrameworkCore;
using Sentinel.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sentinel.Infrastructure.Persistence
{
    public class SentinelDbContext : DbContext
    {
        public SentinelDbContext(
            DbContextOptions<SentinelDbContext> options)
            : base(options)
        { 
        }

        //набор контролируемых сервисов 
        public DbSet<MonitoredService> MonitoredServices => Set<MonitoredService>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            //автоматическое подключение конфиураций сущностей. 
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(SentinelDbContext).Assembly);
        }
    }
}
