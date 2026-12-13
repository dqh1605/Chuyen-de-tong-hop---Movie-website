using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MovieTicket.Models;

namespace MovieTicket.Data
{
    public class AppDBContext : IdentityDbContext<ApplicationUser>
    {
        public AppDBContext(DbContextOptions<AppDBContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Actor_Movie: cau hinh khoa chinh
            modelBuilder.Entity<Actor_Movie>().HasKey(am => new
            {
                am.ActorId,
                am.MovieId
            });
            modelBuilder.Entity<Actor_Movie>()
                .HasOne(m => m.Movie)
                .WithMany(am => am.Actors_Movies)
                .HasForeignKey(m => m.MovieId);
            modelBuilder.Entity<Actor_Movie>()
                .HasOne(m => m.Actor)
                .WithMany(am => am.Actors_Movies)
                .HasForeignKey(m => m.ActorId);

            // ShoppingCart: cau hinh khoa chinh
            modelBuilder.Entity<ShoppingCartItem>()
                .HasOne(s => s.User)
                .WithMany(u => u.shoppingCartItems)
                .HasForeignKey(s => s.UserId);

            // Orders: cau hinh khoa chinh
            modelBuilder.Entity<Orders>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId);

            // OrderItem: cau hinh khoa chinh
            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId);

            // Rating: cau hinh khoa chinh
            modelBuilder.Entity<Rating>().HasKey(r => new
            {
                r.MovieId,
                r.UserId
            });
            modelBuilder.Entity<Rating>()
                .HasOne(m => m.Movie)
                .WithMany(r => r.Ratings)
                .HasForeignKey(m => m.MovieId);
            modelBuilder.Entity<Rating>()
                .HasOne(u => u.User)
                .WithMany(r => r.Ratings)
                .HasForeignKey(u => u.UserId);

            //Subscription relationships
            modelBuilder.Entity<UserSubscription>()
                .HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<UserSubscription>()
                .HasOne(s => s.Plan).WithMany(p => p.UserSubscriptions).HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<UserSubscription>()
                .HasIndex(s => new { s.UserId, s.Status, s.EndDate });

            modelBuilder.Entity<PaymentTransaction>()
                .HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PaymentTransaction>()
                .HasOne(t => t.Subscription).WithMany().HasForeignKey(t => t.SubscriptionId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PaymentTransaction>()
                .HasIndex(t => t.TxnRef).IsUnique();

            base.OnModelCreating(modelBuilder);
        }

        // Dinh nghia table name cho cac model
        public DbSet<Actor> Actors { get; set; }
        public DbSet<Producer> Producers { get; set; }
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Actor_Movie> Actors_Movies { get; set; }


        //Bang cho cac Order
        public DbSet<Orders> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<ShoppingCartItem> ShoppingCartItems { get; set; }

        //Bang cho Rating
        public DbSet<Rating> Ratings { get; set; }

        //Subscription related tables
        public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        public DbSet<UserSubscription> UserSubscriptions { get; set; }
        public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
        }
}

