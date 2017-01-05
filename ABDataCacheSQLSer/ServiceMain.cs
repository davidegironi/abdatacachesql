namespace AB.DataCache.SQL.Service
{
    public partial class ServiceMain : AB.Service.ABServiceBase
    {
        public ServiceMain()
        {
            ServiceWorker serviceWorker1 = new ServiceWorker();
            ServiceManager = new AB.Service.ABServiceManager(60, () => serviceWorker1.Do());

            InitializeComponent();
        }
    }
}
