using backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace backend.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<RiskTask> RiskTasks => Set<RiskTask>();
    public DbSet<ServiceAccount> ServiceAccounts => Set<ServiceAccount>();
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskHistory> TaskHistory => Set<TaskHistory>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Индексы объявлены явно, чтобы сохранить набор из схемы ЛР9.
        configurationBuilder.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");
        ConfigureLookups(modelBuilder);
        ConfigureAccounts(modelBuilder);
        ConfigureUsers(modelBuilder);
        ConfigureTasks(modelBuilder);
        ConfigureHistory(modelBuilder);
    }

    private static void ConfigureLookups(ModelBuilder modelBuilder)
    {
        var role = modelBuilder.Entity<Role>();
        role.ToTable("roles");
        role.HasKey(r => r.Code).HasName("roles_pkey");
        role.Property(r => r.Code).HasColumnName("code").HasConversion<string>().HasMaxLength(20).ValueGeneratedNever();
        role.Property(r => r.Name).HasColumnName("name").HasMaxLength(80);
        role.HasData(
            new Role(UserRole.Analyst, "Аналитик ИБ"),
            new Role(UserRole.Coordinator, "Координатор"),
            new Role(UserRole.SysAdmin, "Системный администратор"));

        var status = modelBuilder.Entity<TaskStatusEntry>();
        status.ToTable("statuses");
        status.HasKey(s => s.Code).HasName("statuses_pkey");
        status.Property(s => s.Code).HasColumnName("code").HasConversion<string>().HasMaxLength(20).ValueGeneratedNever();
        status.Property(s => s.Name).HasColumnName("name").HasMaxLength(80);
        status.HasData(
            new TaskStatusEntry(RiskTaskStatus.New, "Зарегистрирована"),
            new TaskStatusEntry(RiskTaskStatus.InProgress, "В работе"),
            new TaskStatusEntry(RiskTaskStatus.Closed, "Риск устранён"),
            new TaskStatusEntry(RiskTaskStatus.Cancelled, "Отменена"));
    }

    private static void ConfigureAccounts(ModelBuilder modelBuilder)
    {
        var account = modelBuilder.Entity<ServiceAccount>();
        account.ToTable("service_accounts");
        account.HasKey(a => a.Id).HasName("service_accounts_pkey");
        account.Property(a => a.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        account.Property(a => a.SamAccountName).HasColumnName("sam_account_name").HasMaxLength(64).IsRequired();
        account.Property(a => a.OwnerName).HasColumnName("owner_name").HasMaxLength(150);
        account.Property(a => a.RelatedSystems).HasColumnName("related_systems").HasMaxLength(300);
        account.Property(a => a.IsPrivileged).HasColumnName("is_privileged");
        account.Property(a => a.PasswordNeverExpires).HasColumnName("password_never_expires");
        account.Property(a => a.IsGmsaCompatible).HasColumnName("is_gmsa_compatible");
        account.Property(a => a.IsEnabled).HasColumnName("is_enabled");
        account.Property(a => a.PasswordChangedAt).HasColumnName("password_changed_at");
        account.Property(a => a.LastLogonAt).HasColumnName("last_logon_at");
        account.Property(a => a.HasSpn).HasColumnName("has_spn");
        account.Property(a => a.HasUnconstrainedDelegation).HasColumnName("has_unconstrained_delegation");
        account.HasIndex(a => a.SamAccountName).IsUnique().HasDatabaseName("service_accounts_sam_account_name_key");
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.ToTable("users");
        user.HasOne<Role>().WithMany().HasForeignKey(u => u.Role)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("users_role_fkey");
        user.HasKey(u => u.Id).HasName("users_pkey");
        user.Property(u => u.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        user.Property(u => u.Login).HasColumnName("login").HasMaxLength(50).IsRequired();
        user.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
        user.Property(u => u.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20);
        user.Property(u => u.PasswordHash).HasColumnName("password_hash").HasColumnType("varchar").IsRequired();
        user.HasIndex(u => u.Login).IsUnique().HasDatabaseName("users_login_key");
    }

    private static void ConfigureTasks(ModelBuilder modelBuilder)
    {
        var task = modelBuilder.Entity<RiskTask>();
        task.ToTable("risk_tasks", table =>
        {
            table.HasCheckConstraint("risk_tasks_title_check", "char_length(btrim(title)) BETWEEN 5 AND 80");
            table.HasCheckConstraint("risk_tasks_description_check",
                "char_length(btrim(description)) BETWEEN 10 AND 500");
            table.HasCheckConstraint("risk_tasks_assignee_check",
                "assignee_user_id IS DISTINCT FROM created_by_user_id");
            table.HasCheckConstraint("risk_tasks_in_progress_assignee_check",
                "status <> 'InProgress' OR assignee_user_id IS NOT NULL");
            table.HasCheckConstraint("risk_tasks_closed_result_check",
                "status <> 'Closed' OR NULLIF(btrim(result), '') IS NOT NULL");
        });
        task.HasKey(t => t.Id).HasName("risk_tasks_pkey");
        task.Property(t => t.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        task.Property(t => t.Number).HasColumnName("number").HasMaxLength(20).IsRequired();
        task.Property(t => t.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
        task.Property(t => t.Description).HasColumnName("description").HasMaxLength(500).IsRequired();
        task.Property(t => t.Status).HasColumnName("status").HasConversion<string>()
            .HasMaxLength(20).HasDefaultValue(RiskTaskStatus.New);
        task.Property(t => t.ServiceAccountId).HasColumnName("service_account_id");
        task.Property(t => t.CreatedByUserId).HasColumnName("created_by_user_id");
        task.Property(t => t.AssigneeUserId).HasColumnName("assignee_user_id");
        task.Property(t => t.DueDate).HasColumnName("due_date");
        task.Property(t => t.Result).HasColumnName("result").HasMaxLength(1000);
        task.Property(t => t.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        task.Property(t => t.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");

        task.HasOne<TaskStatusEntry>().WithMany().HasForeignKey(t => t.Status)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("risk_tasks_status_fkey");
        task.HasOne(t => t.ServiceAccount).WithMany().HasForeignKey(t => t.ServiceAccountId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("risk_tasks_service_account_id_fkey");
        task.HasOne(t => t.CreatedByUser).WithMany().HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("risk_tasks_created_by_user_id_fkey");
        task.HasOne(t => t.AssigneeUser).WithMany().HasForeignKey(t => t.AssigneeUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("risk_tasks_assignee_user_id_fkey");

        task.HasIndex(t => t.Number).IsUnique().HasDatabaseName("risk_tasks_number_key");
        task.HasIndex(t => t.Status).HasDatabaseName("risk_tasks_status_idx");
        task.HasIndex(t => t.ServiceAccountId).HasDatabaseName("risk_tasks_service_account_id_idx");

        // Встроенная версия строки PostgreSQL для конфликтующих PATCH.
        task.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();
    }

    private static void ConfigureHistory(ModelBuilder modelBuilder)
    {
        var history = modelBuilder.Entity<TaskHistory>();
        history.ToTable("task_history", table =>
            table.HasCheckConstraint("task_history_action_check", "action IN ('Created', 'Assigned', 'StatusChanged')"));
        history.HasKey(h => h.Id).HasName("task_history_pkey");
        history.Property(h => h.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        history.Property(h => h.TaskId).HasColumnName("task_id");
        history.Property(h => h.ChangedByUserId).HasColumnName("changed_by_user_id");
        history.Property(h => h.Action).HasColumnName("action").HasMaxLength(20).IsRequired();
        history.Property(h => h.OldValue).HasColumnName("old_value").HasMaxLength(50);
        history.Property(h => h.NewValue).HasColumnName("new_value").HasMaxLength(50);
        history.Property(h => h.ChangedAt).HasColumnName("changed_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        history.HasOne<RiskTask>().WithMany().HasForeignKey(h => h.TaskId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("task_history_task_id_fkey");
        history.HasOne<User>().WithMany().HasForeignKey(h => h.ChangedByUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("task_history_changed_by_user_id_fkey");
    }
}
