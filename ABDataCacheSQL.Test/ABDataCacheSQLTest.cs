using NUnit.Framework;
using System;
using System.Configuration;
using System.IO;
using System.Linq;

namespace AB.DataCache.SQL.Test
{
    [TestFixture]
    public partial class ABDataCacheSQLTest
    {
        ABDataCacheSQL dataCacheSQL = null;

        public ABDataCacheSQLTest()
        {
            var configFile = Path.Combine(AppContext.BaseDirectory, $"{typeof(ABDataCacheSQLTest).Assembly.GetName().Name}.dll.config");
            var configMap = new ExeConfigurationFileMap { ExeConfigFilename = configFile };
            var configuration = ConfigurationManager.OpenMappedExeConfiguration(configMap, ConfigurationUserLevel.None);
            var connectionString = configuration.AppSettings.Settings["datacachesqlConnectionString"]?.Value;

            dataCacheSQL = new ABDataCacheSQL(connectionString);

            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
        }

        [Test]
        public void Count()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.Not.EqualTo(-1));
            Assert.That(dataCacheSQL.Upsert("test", "test"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.Not.EqualTo(0));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void Truncate()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test", "test"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test2", "test"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.Not.EqualTo(0));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void Upsert()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test", "test"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(1));
            Assert.That(dataCacheSQL.Upsert("test2", "test"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(2));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void Get()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test", "test"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Get("test"), Is.EqualTo("test"));
            Assert.That(dataCacheSQL.Get("test", "%est2"), Is.EqualTo(null));
            Assert.That(dataCacheSQL.Get("test", "%es%"), Is.EqualTo("test"));
            Assert.That(dataCacheSQL.Upsert("test", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Get("test"), Is.EqualTo("test2"));
            Assert.That(dataCacheSQL.Get("test", "%es%"), Is.EqualTo("test2"));
            Assert.That(dataCacheSQL.Get("test", "%est2"), Is.EqualTo("test2"));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void GetLike()
        {
            bool isfound = false;
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test_101", "test1"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_202", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_312", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Get("test", ref isfound), Is.EqualTo(null));
            Assert.That(isfound, Is.EqualTo(false));
            Assert.That(dataCacheSQL.Get("test_101", ref isfound), Is.EqualTo("test1"));
            Assert.That(isfound, Is.EqualTo(true));
            Assert.That(dataCacheSQL.GetLike("test_%").Length, Is.EqualTo(3));
            Assert.That(dataCacheSQL.GetLike("test_%0%").Length, Is.EqualTo(2));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void GetLikeOrder()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test_101", "test1", DateTime.Now.AddDays(-1)), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_202", "test2", DateTime.Now), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_312", "test3", DateTime.Now.AddDays(1)), Is.EqualTo(true));
            Assert.That(dataCacheSQL.GetLike("test_%", true)[0].Value, Is.EqualTo("test1"));
            Assert.That(dataCacheSQL.GetLike("test_%", false)[0].Value, Is.EqualTo("test3"));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void Remove()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test1", "test1"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test2", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(2));
            Assert.That(dataCacheSQL.Remove("test3"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(2));
            Assert.That(dataCacheSQL.Upsert("test3", "test3"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("tesa4", "tesa4"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(4));
            Assert.That(dataCacheSQL.RemoveLike("test%"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(1));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));

            ABDataCacheSQL.Item[] items = null;
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test1", "test1"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test2", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(2));
            items = dataCacheSQL.GetLike("test2");
            Assert.That(dataCacheSQL.Remove(items[0].Id), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(1));
            Assert.That(dataCacheSQL.Upsert("test2", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(2));
            Assert.That(dataCacheSQL.Upsert("test3", "test3"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("tesa4", "tesa4"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(4));
            items = dataCacheSQL.GetLike("test%");
            Assert.That(dataCacheSQL.Remove(items.Select(r => r.Id).Distinct().ToArray()), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(1));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }

        [Test]
        public void Purge()
        {
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
            Assert.That(dataCacheSQL.Upsert("test_101", "test1", (Nullable<DateTime>)DateTime.Now.AddDays(-1)), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_202", "test2"), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_312", "test2", (Nullable<DateTime>)DateTime.Now.AddDays(1)), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Upsert("test_103", "test1", (Nullable<DateTime>)DateTime.Now.AddDays(-1)), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(4));
            Assert.That(dataCacheSQL.Purge(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(2));
            Assert.That(dataCacheSQL.Truncate(), Is.EqualTo(true));
            Assert.That(dataCacheSQL.Count(), Is.EqualTo(0));
        }
    }
}
