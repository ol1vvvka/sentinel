using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sentinel.Domain.Entities;
using Sentinel.Domain.Constants;

namespace Sentinel.Infrastructure.Persistence.Configurations
{
    public class MonitoredServiceConfiguration
        : IEntityTypeConfiguration<MonitoredService>
    {
        public void Configure(
            EntityTypeBuilder<MonitoredService> builder)
        {
            // Настройка таблицы и ограничений целостности.
            builder.ToTable("monitored_services", table =>
            {
                table.HasCheckConstraint(
                    "ck_monitored_services_check_interval",
                    "check_interval_seconds > 0");

                table.HasCheckConstraint(
                    "ck_monitored_services_timeout",
                    "timeout_seconds > 0");
            });

            // Первичный ключ генерируется доменной сущностью.
            builder.HasKey(service => service.Id);

            builder.Property(service => service.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            // Основная информация о сервисе.
            builder.Property(service => service.Name)
                .HasColumnName("name")
                .HasMaxLength(MonitoredServiceConstraints.MaxNameLength)
                .IsRequired();

            builder.Property(service => service.Description)
                .HasColumnName("description")
                .HasMaxLength(MonitoredServiceConstraints.MaxDescriptionLength)
                .IsRequired(false);

            builder.Property(service => service.Url)
                .HasColumnName("url")
                .HasMaxLength(MonitoredServiceConstraints.MaxUrlLength)
                .IsRequired();

            // Параметры мониторинга.
            builder.Property(service => service.CheckIntervalSeconds)
                .HasColumnName("check_interval_seconds")
                .IsRequired();

            builder.Property(service => service.TimeoutSeconds)
                .HasColumnName("timeout_seconds")
                .IsRequired();

            builder.Property(service => service.IsEnabled)
                .HasColumnName("is_enabled")
                .IsRequired();

            // Временные метки.
            builder.Property(service => service.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            builder.Property(service => service.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired(false);
        }
    }
}