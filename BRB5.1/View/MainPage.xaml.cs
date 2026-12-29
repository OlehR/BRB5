using BarcodeScanning;
using BL;
using BL.Connector;
using BRB5;
using BRB5.Model;
using BRB6.View;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Docs = BRB6.View.Docs;

//[assembly: Xamarin.Forms.Dependency(typeof(AndroidStorageManager))]

namespace BRB6
{
    public partial class MainPage 
    {
        public ObservableCollection<TypeDoc> OCTypeDoc { get; set; }
        private CancellationTokenSource _notSaveDocCts;
        Connector c;
        DB db;
        BL.BL Bl;
        double _PB = 0.0;
        public double PB { get { return _PB; } set { _PB = value; OnPropertyChanged(nameof(PB)); } }
        public string Login { get; set; }
        public string Barcode { get; set; }
        public string Password { get; set; }
        public IEnumerable<LoginServer> LS { get; set; }

        public int SelectedLS { get { return LS == null || LS.Count() == 1 ? 0 : LS.ToList().FindIndex(x => x.Code == Config.LoginServer); } set { Config.LoginServer = LS.ToList()[value].Code; } }
        public bool IsVisLS { get; set; } = true;
        private bool _IsVisibleBack = false;
        public bool IsVisibleBack { get { return _IsVisibleBack; } set { _IsVisibleBack = value; OnPropertyChanged(nameof(IsVisibleBack)); } }
        public string Ver { get { return"BRB6 (" + AppInfo.VersionString + ")"; } }
        public string Company { get { return  Config.NameCompany; } }
        public bool IsSoftKeyboard { get { return Config.IsSoftKeyboard; } }

        private TypeDoc CurrentTypeDoc;
        public bool IsVisScan { get { return Config.IsVisScan; } }
        bool _IsVisBarCode = false;
        public bool IsVisBarCode { get { return _IsVisBarCode; } set { _IsVisBarCode = value; OnPropertyChanged(nameof(IsVisBarCode)); } }
        CameraView BarcodeScaner;
        public MainPage()
        {
            try
            {
                ProtoBRB.Init();
                Debug.WriteLine($"MainPage => {ProtoBRB.GetPathDB}");
                db = DB.GetDB(ProtoBRB.GetPathDB);
                Bl = BL.BL.GetBL();
                Config.Company = db.GetConfig<eCompany>("Company");
                OCTypeDoc = [];
                InitializeComponent();
                Init();
                Config.BarCode = BarCode;
                if (Config.Company == eCompany.NotDefined) _ = Navigation.PushAsync(new Settings());
                BindingContext = this;                
            }
            catch (Exception ex)
            {
                _ = DisplayAlert("Помилка", "Не вдалось ініціалізувати програму. " + ex.Message + '\n' +ex.StackTrace, "OK");
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }
        
        public void Dispose() { Config.BarCode -= BarCode; }
        void BarCode(string pBC)
        {
            Barcode = pBC;
            if (IsVisScan)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    IsVisBarCode = false;
                    BarcodeScaner.CameraEnabled = false;
                });
            }
            OnButtonLogin(null, null);
        }

        private void OnButtonLogin(object sender, System.EventArgs e)
        {
            _ = Task.Run(async () =>
            {
                var r = await c.LoginAsync(Login, Password, Config.LoginServer,Barcode);
                Barcode = null;
                if (r.State == 0)
                {                    
                    Dispatcher.Dispatch(() =>
                    {
                        ShowMenuItems(c.GetTypeDoc(Config.Role, Config.LoginServer), false, true);

#if IOS          
                        var screenHeight = DeviceDisplay.MainDisplayInfo.Height / DeviceDisplay.MainDisplayInfo.Density;
                        var navigationBarHeight = 70;
                        ListDocsButton.HeightRequest = screenHeight-navigationBarHeight;
#endif

                        SLLogin.IsVisible = false;
                        ListDocs.IsVisible = true;
                    });
                    Bl.OnButtonLogin(Login, Password, DeviceInfo.Platform == DevicePlatform.Android);

                    Login = db.GetConfig<string>("Login");
                    OnPropertyChanged(nameof(Login));
                }
                else
                    Dispatcher.Dispatch(() =>
                    {
                        _ = DisplayAlert("Проблеми з авторизацією", r.TextError +" "+ r.Data, "OK");
                    });
            });
        }

        private async void OnItemTapped(object sender, ItemTappedEventArgs e)
        {
            if (e.Item == null) return;

            // Отримання вибраного елемента
            var vTypeDoc = e.Item as TypeDoc;
            CurrentTypeDoc = vTypeDoc;

            if (Config.IsVisScan)
            {
                var cameraStatus = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (cameraStatus != PermissionStatus.Granted)
                    cameraStatus = await Permissions.RequestAsync<Permissions.Camera>();

                if (cameraStatus != PermissionStatus.Granted)
                {
                    await DisplayAlert("Помилка", "Потрібен дозвіл камери", "OK", FlowDirection.MatchParent);
                    return;
                }
            }

            var FileStatus = await Permissions.CheckStatusAsync<Permissions.StorageWrite >();
            if (FileStatus != PermissionStatus.Granted)
                FileStatus = await Permissions.RequestAsync<Permissions.StorageWrite>();

            if (FileStatus != PermissionStatus.Granted)
            {
                //await DisplayAlert("Помилка", "Потрібен дозвіл StorageWrite", "OK", FlowDirection.MatchParent);
                //return;
            }
            //Debug.WriteLine($"{DateTime.Now} Error vTypeDoc={vTypeDoc.CodeDoc}");
            
                        
            switch (vTypeDoc.KindDoc)
            {
                case eKindDoc.PriceCheck:
                    if(Config.LocalCompany==eCompany.Sim23) await Navigation.PushAsync(new PriceCheckSim23(vTypeDoc));
                    else await Navigation.PushAsync(new PriceCheckUniversal(vTypeDoc));
                    break;
                case eKindDoc.Normal:
                case eKindDoc.Simple:
                case eKindDoc.NormalNoEdit:
                    await Navigation.PushAsync(new Docs(vTypeDoc));
                    break;
                case eKindDoc.RaitingDoc:
                    await Navigation.PushAsync(new RaitingDoc(vTypeDoc));
                    break;
                case eKindDoc.RaitingTempate:
                    await Navigation.PushAsync(new RaitingTemplatesEdit());
                    break;
                case eKindDoc.RaitingTemplateCreate:
                    await Navigation.PushAsync(new RaitingDocsEdit(vTypeDoc));
                    break;
                case eKindDoc.PlanCheck:
                    await Navigation.PushAsync(new PlanCheckPrice());
                    break;
                case eKindDoc.ExpirationDate:
                    await Navigation.PushAsync(new ExpirationDate());
                    break;
                case eKindDoc.LotsCheck:
                case eKindDoc.Lot:
                    await Navigation.PushAsync(new LotsCheck(vTypeDoc));
                    break;
                case eKindDoc.DocCheck:
                    await Navigation.PushAsync(new DocItemCheck());
                    break;
                case eKindDoc.ScanBarCode:
                    await Navigation.PushAsync(new ScanBarCode(vTypeDoc));
                    break;
                case eKindDoc.NotDefined:
                    Dispatcher.Dispatch(() =>
                    {
                        var r = c.GetTypeDoc(Config.Role, Config.LoginServer, vTypeDoc.Group).Where(x => x.KindDoc != eKindDoc.NotDefined);
                        ShowMenuItems(r, true, false);
                    });
                    break;
                default:
                    break;
            }

            // Скидання вибраного елемента, щоб зняти виділення
            ((ListView)sender).SelectedItem = null;
        }

        void Init()
        {
            try
            {
                _ = LocationBrb.GetCurrentLocation(db.GetWarehouse());
                Login = db.GetConfig<string>("Login");
                Bl.Init();
                c = ConnectorBase.GetInstance();
                if (c != null)
                {
                    LS = c.LoginServer();
                    if (LS == null || LS.Count() == 1)
                    {
                        IsVisLS = false;
                        Config.LoginServer = LS.First().Code;
                    }
                }
                
            }catch (Exception ex)
            {
                _ = DisplayAlert("Помилка Init", "Не вдалось ініціалізувати програму. " + ex.Message, "OK");
                System.Diagnostics.Debug.WriteLine(ex);
            }
            }
        bool IsFirstTime = true;
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (IsVisScan)
            {
                BarcodeScaner = Helper.GetCameraView();
                BarcodeScaner.OnDetectionFinished += CameraView_OnDetectionFinished;
                GridZxing.Children.Add(BarcodeScaner);
            }
#if ANDROID
            if (Config.NativeBase != null && await Config.NativeBase.CheckNewVerAsync())
            {
                SLLogin.IsVisible = false;
                ListDocs.IsVisible = false;
                ExitLabel.IsVisible = false;
                UpdateLayout.IsVisible = true;

                CurrentVersionLabel.Text = $"У вас версія: {AppInfo.Current.VersionString}";
                TargetVersionLabel.Text = $"Завантажується нова версія...";

                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Config.NativeBase.InstallAsync(Progress);
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            StatusLabel.Text = "Завантаження завершено";
                            BtnExitApp.IsVisible = true; 
                        });
                    }
                    catch (Exception ex)
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            StatusLabel.Text = "Помилка завантаження файлу";
                            BtnExitApp.IsVisible = true;
                        });
                    }
                });                
                return;
            }
#endif
            if(IsFirstTime)
            {
                if (Config.IsAutoLogin)
                {
                    Password = db.GetConfig<string>("Password");
                    if (!string.IsNullOrEmpty(Password))
                        OnButtonLogin(null, null);
                }
                IsFirstTime = false;
            }
            if (CurrentTypeDoc != null)
            {
                var r = c.GetTypeDoc(Config.Role, Config.LoginServer, CurrentTypeDoc.Group).Where(x => x.KindDoc != eKindDoc.NotDefined);
                ShowMenuItems(r, true, false);
            }           

//#if ANDROID
//            if (Config.NativeBase != null && await Config.NativeBase.CheckNewVerAsync())
//            {
//                var res = await DisplayAlert("Оновлення доступне", "Доступна нова версія. Бажаєте встановити?", "Yes", "No");
//                MyProgress.IsVisible = true;
//                if (res)
//                    _ = Task.Run(async () => Config.NativeBase.InstallAsync(Progress));
//            }
//#endif
        }
        private void OnExitAppClicked(object sender, EventArgs e)
        {
            Application.Current?.Quit();
        }
        void Progress(double pProgress) => MainThread.BeginInvokeOnMainThread(() => PB = pProgress);
        protected override void OnDisappearing()  
        {  
            base.OnDisappearing();
            CancelNotSaveDocLoad();
            if (IsVisScan) BarcodeScaner.CameraEnabled = false;
        }
        protected override bool OnBackButtonPressed()
        {
            if (IsVisibleBack)
            {
                BackToMainList(this, EventArgs.Empty);
                return true;
            }
            return base.OnBackButtonPressed();
        }
        private async void OnSettingsClicked(object sender, EventArgs e) { await Navigation.PushAsync(new Settings()); CurrentTypeDoc = null;  }

        private void OnAuthorizationClicked(object sender, EventArgs e)
        {
            CancelNotSaveDocLoad();
            ListDocs.IsVisible = false;
            ExitLabel.IsVisible = false;
            SLLogin.IsVisible = true;
        }
        private void BackToMainList(object sender, EventArgs e)
        {
            CurrentTypeDoc = null;
            Dispatcher.Dispatch(() =>
            {
                ShowMenuItems(c.GetTypeDoc(Config.Role, Config.LoginServer), false, true);
            });
        }

        private void CancelNotSaveDocLoad()
        {
            _notSaveDocCts?.Cancel();
            _notSaveDocCts?.Dispose();
            _notSaveDocCts = null;
        }

        private void ShowMenuItems(IEnumerable<TypeDoc> pItems, bool pIsVisibleBack, bool pIsVisibleExit)
        {
            CancelNotSaveDocLoad();
            var cts = new CancellationTokenSource();
            _notSaveDocCts = cts;

            var items = pItems?.ToList() ?? [];

            OCTypeDoc?.Clear();
            foreach (var item in items)
                OCTypeDoc.Add(item);

            IsVisibleBack = pIsVisibleBack;
            ExitLabel.IsVisible = pIsVisibleExit;

            _ = LoadNotSaveDocAsync(items, cts.Token);
        }

        private async Task LoadNotSaveDocAsync(List<TypeDoc> pItems, CancellationToken pToken)
        {
            var docItems = pItems.Where(x => x.KindDoc != eKindDoc.NotDefined).ToList();
            if (docItems.Count == 0 || db == null)
                return;

            await Task.Run(() =>
            {
                foreach (var item in docItems)
                {
                    if (pToken.IsCancellationRequested)
                        return;

                    var value = db.GetNotSaveDoc(item);

                    if (pToken.IsCancellationRequested)
                        return;

                    if (item.NotSaveDoc != value)
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            if (!pToken.IsCancellationRequested)
                                item.NotSaveDoc = value;
                        });
                    }
                }
            });
        }

        private async void BarcodeClick(object sender, EventArgs e)
        {
            if (IsVisScan)
            {
                var cameraStatus = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (cameraStatus != PermissionStatus.Granted)
                    cameraStatus = await Permissions.RequestAsync<Permissions.Camera>();

                if (cameraStatus != PermissionStatus.Granted)
                {
                    await DisplayAlert("Помилка", "Потрібен дозвіл камери", "OK", FlowDirection.MatchParent);
                    return;
                }

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    IsVisBarCode = !IsVisBarCode;
                    BarcodeScaner.CameraEnabled = IsVisBarCode;
                });
            }
        }
        private void CameraView_OnDetectionFinished(object sender, BarcodeScanning.OnDetectionFinishedEventArg e)
        {
            if (e.BarcodeResults.Length > 0)
            {
                BarcodeScaner.PauseScanning = true;

                BarCode(e.BarcodeResults[0].DisplayValue);

                Task.Run(async () => {
                    await Task.Delay(1000);
                    BarcodeScaner.PauseScanning = false;
                });
            }
        }

        private void Exit(object sender, TappedEventArgs e)
        {
            Password = string.Empty;
            Config.IsAutoLogin = false;
            db.SetConfig<bool>("IsAutoLogin", Config.IsAutoLogin);
            db.SetConfig<string>("Password", Password);
            passwordEntry.Text = Password;
            loginEntry.Text = string.Empty;
            OnAuthorizationClicked(null, null);
        }
    }
}