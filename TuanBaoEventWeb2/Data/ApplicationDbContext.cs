
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Bảng quản lý sự kiện
        public DbSet<Event> Events { get; set; }

        // Bảng quản lý đăng ký sự kiện
        public DbSet<Booking> Bookings { get; set; }

        // Bảng quản lý thực đơn nhà hàng
        public DbSet<Menu> Menus { get; set; }
        public DbSet<EventMenu> EventMenus { get; set; }
        protected override void OnModelCreating(
    ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<EventMenu>()
                .HasKey(em => new { em.EventId, em.MenuId });

            builder.Entity<EventMenu>()
                .HasOne(em => em.Event)
                .WithMany()
                .HasForeignKey(em => em.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventMenu>()
                .HasOne(em => em.Menu)
                .WithMany()
                .HasForeignKey(em => em.MenuId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
