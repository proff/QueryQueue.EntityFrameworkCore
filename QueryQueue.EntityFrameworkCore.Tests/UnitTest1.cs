using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using QueryQueue.EntityFrameworkCore.Tests.Models;

namespace QueryQueue.EntityFrameworkCore.Tests
{
    public class Tests
    {
        [SetUp]
        public void Setup()
        {
        }

        [Test]
        public async Task Test1()
        {
            var builder = new DbContextOptionsBuilder<AdventureWorks2017Context>();
            builder.UseSqlServer("Data Source=(local);Initial Catalog=AdventureWorks2017;Integrated Security=True;TrustServerCertificate=True");
            builder.UseQueryQueue();
            var context = new AdventureWorks2017Context(builder.Options);
            var tasks = new List<Task<AddressType[]>>();
            for (var i = 0; i < 10; i++)
            {
                tasks.Add(EntityFrameworkQueryableExtensions.ToArrayAsync(context.AddressTypes));
            }

            await Task.WhenAll(tasks);
        }

        [Test]
        public async Task Test2()
        {
            var builder = new DbContextOptionsBuilder<AdventureWorks2017Context>();
            builder.UseSqlServer("Data Source=(local);Initial Catalog=AdventureWorks2017;Integrated Security=True;TrustServerCertificate=True");
            builder.UseLazyLoadingProxies();
            builder.UseQueryQueue();
            var context = new AdventureWorks2017Context(builder.Options);
            var tasks = new List<Task<Product[]>>();
            var arr = await context.Products.AsQueryable().ToArrayAsync();
            var arr2= context.Products.AsQueryable().ToArrayAsync();
            foreach (var product in arr)
            {
                var subcategory = product.ProductSubcategory;
                var category = subcategory?.ProductCategory;
                tasks.Add(context.Products.AsQueryable().ToArrayAsync());
            }

            await arr2;
            await Task.WhenAll(tasks);
        }

        [Test]
        public async Task Test3()
        {
            var builder = new DbContextOptionsBuilder<AdventureWorks2017Context>();
            builder.UseSqlServer("Data Source=(local);Initial Catalog=AdventureWorks2017;Integrated Security=True;TrustServerCertificate=True");
            builder.UseLazyLoadingProxies();
            builder.UseQueryQueue();
            var context = new AdventureWorks2017Context(builder.Options);
            var products = await context.Products.Where(a=>a.ProductSubcategory.ProductCategory!=null).FirstAsync();
            await context.ProductCategories.AsQueryable().Where(a => a.ProductCategoryId == products.ProductSubcategory.ProductCategory.ProductCategoryId)
                .ToArrayAsync();
        }
    }
}