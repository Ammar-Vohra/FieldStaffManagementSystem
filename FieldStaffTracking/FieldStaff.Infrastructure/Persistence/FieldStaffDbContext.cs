
using FieldStaff.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FieldStaff.Infrastructure.Persistence
{
    public class FieldStaffDbContext : DbContext
    {
        public FieldStaffDbContext(
            DbContextOptions<FieldStaffDbContext> options)
            : base(options)
        {
        }

        // =========================================
        // DbSets
        // =========================================

        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Customer> Customers { get; set; }

        public DbSet<ServiceTask> ServiceTasks { get; set; }
        public DbSet<StatusTask> TaskStatuses { get; set; }
        public DbSet<TaskPriority> TaskPriorities { get; set; }

        public DbSet<TaskStatusHistory> TaskStatusHistories { get; set; }
        public DbSet<TaskAssignmentHistory> TaskAssignmentHistories { get; set; }

        public DbSet<Menu> Menus { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        // Dynamic Authorization

        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserPermission> UserPermissions { get; set; }
        public DbSet<RoleMenu> RoleMenus { get; set; }

        // Chatbot

        public DbSet<ChatConversation> ChatConversations { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        public DbSet<KnowledgeDocument> KnowledgeDocuments { get; set; }
        public DbSet<DocumentChunk> DocumentChunks { get; set; }


        // =========================================
        // MODEL CONFIGURATION
        // =========================================

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Load all IEntityTypeConfiguration classes
            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(FieldStaffDbContext).Assembly
            );

            // =========================================
            // MENU-PERMISSION RELATIONSHIP
            // =========================================

            modelBuilder.Entity<Menu>()
                .HasOne(m => m.Permission)
                .WithMany()
                .HasForeignKey(m => m.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);




            // =========================================
            // BASE ENTITY AUDIT RELATIONSHIPS
            // =========================================

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    var entity = modelBuilder.Entity(entityType.ClrType);

                    entity.HasOne(typeof(User), null)
                        .WithMany()
                        .HasForeignKey(nameof(BaseEntity.CreatedBy))
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(typeof(User), null)
                        .WithMany()
                        .HasForeignKey(nameof(BaseEntity.UpdatedBy))
                        .OnDelete(DeleteBehavior.Restrict);
                }
            }


            // =========================================
            // GLOBAL QUERY FILTERS
            // =========================================

            modelBuilder.Entity<User>()
                .HasQueryFilter(u => !u.IsDeleted);

            modelBuilder.Entity<Role>()
                .HasQueryFilter(r => !r.IsDeleted);

            modelBuilder.Entity<Customer>()
                .HasQueryFilter(c => !c.IsDeleted);

            modelBuilder.Entity<ServiceTask>()
                .HasQueryFilter(t => !t.IsDeleted);

            modelBuilder.Entity<StatusTask>()
                .HasQueryFilter(s => !s.IsDeleted);

            modelBuilder.Entity<TaskPriority>()
                .HasQueryFilter(p => !p.IsDeleted);

            modelBuilder.Entity<TaskAssignmentHistory>()
                .HasQueryFilter(h => !h.ServiceTask.IsDeleted);

            modelBuilder.Entity<Menu>()
                .HasQueryFilter(m => !m.IsDeleted);

            modelBuilder.Entity<Permission>()
                .HasQueryFilter(p => !p.IsDeleted);

            modelBuilder.Entity<UserPermission>()
                .HasQueryFilter(up => !up.IsDeleted);

            modelBuilder.Entity<RolePermission>()
                .HasQueryFilter(rp => !rp.IsDeleted);

            modelBuilder.Entity<RoleMenu>()
                .HasQueryFilter(rm => !rm.IsDeleted);
            
            modelBuilder.Entity<ChatConversation>()
                .HasQueryFilter(c => !c.User.IsDeleted);

            modelBuilder.Entity<ChatMessage>()
                .HasQueryFilter(c => !c.Conversation.User.IsDeleted);
            modelBuilder.Entity<KnowledgeDocument>()
                .HasQueryFilter(d => !d.IsDeleted);

            modelBuilder.Entity<DocumentChunk>()
                .HasQueryFilter(c => !c.IsDeleted);
        }
    }
}
