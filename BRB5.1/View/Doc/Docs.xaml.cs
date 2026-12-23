using BL;
using BL.Connector;
using BRB5.Model;
using System.Collections.ObjectModel;
using Microsoft.Maui.Controls.Compatibility;
using BRB5;
using Grid = Microsoft.Maui.Controls.Grid;
using BarcodeScanning;
using Utils;
using CommunityToolkit.Maui.Alerts;
using System.Diagnostics;



#if ANDROID
using Android.Views;
#endif

namespace BRB6.View
{
    public partial class Docs
    {
        double _PB = 0.0;
        public double PB { get { return _PB; } set { _PB = value; OnPropertyChanged(nameof(PB)); } }
        private Connector c = ConnectorBase.GetInstance();
        private TypeDoc TypeDoc;
        DB db => DB.Db;
        BL.BL Bl => BL.BL.Bl;
        private ObservableCollection<DocVM> _MyDocsR;
        public ObservableCollection<DocVM> MyDocsR { get { return _MyDocsR; } set { _MyDocsR = value; OnPropertyChanged(nameof(MyDocsR)); } }
        bool _IsVisZKPO = false;
        public bool IsVisZKPO { get { return _IsVisZKPO; } set { _IsVisZKPO = value; OnPropertyChanged(nameof(IsVisZKPO)); OnPropertyChanged(nameof(F1Text)); } }
        string _ZKPOstr = "";
        public string ZKPOstr { get { return _ZKPOstr; } set { _ZKPOstr = value; OnPropertyChanged(nameof(ZKPOstr)); } }
        public string F1Text { get { return IsVisZKPO ? "Без ф-тра" : "ЗКПО"; } }
        bool _IsVisBarCode = false;
        public bool IsVisBarCode { get { return _IsVisBarCode; } set { _IsVisBarCode = value; OnPropertyChanged(nameof(IsVisBarCode)); } }
        public bool IsViewOut { get { return TypeDoc.IsViewOut; } }
        public bool IsSoftKeyboard { get { return Config.IsSoftKeyboard; } }
        public bool IsVisScan { get { return Config.IsVisScan; } }
        CameraView BarcodeScaner;
        public bool IsVisCreateDoc { get { return TypeDoc.TypeCreateDoc != eTypeCreateDoc.NotDefined; } }
        public bool IsVisButtonCreateDoc { get { return IsVisCreateDoc && Config.LocalCompany==eCompany.Sim23; } }
        //public bool IsVisCreateDoc { get { return true; } }
        // Стара панель
        public bool IsOldPanelVisible => Config.IsVisF_Keys;
        private DocVM CreatedDoc = null;
        public Docs(TypeDoc pTypeDoc )
        {
            Debug.WriteLine($"Error Docs({pTypeDoc.CodeDoc})");
            TypeDoc = pTypeDoc;
            Config.BarCode = BarCode;
            BindingContext = this;
            InitializeComponent();
            Config.OnProgress = Progress;
            Task.Run(async () => {
                if (!TypeDoc.IsOnlyHttp) Refresh();
                await c.LoadDocsDataAsync(TypeDoc.CodeDoc, null, false);
                Refresh();             
            });
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (IsVisScan)
            {
                BarcodeScaner = Helper.GetCameraView();
                BarcodeScaner.OnDetectionFinished += CameraView_OnDetectionFinished;
                GridZxing.Children.Add(BarcodeScaner);
            }
            if (!IsSoftKeyboard)
            {
#if ANDROID
            MainActivity.Key+= OnPageKeyDown;
#endif
            }           
            //Refresh();
        }

        void Refresh()
        {
            MyDocsR = Config.IsFilterSave && ZKPOstr.Length > 2 ? Bl.SetColorType(db.GetDoc(TypeDoc, null, ZKPOstr)) : Bl.SetColorType(db.GetDoc(TypeDoc));
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (MyDocsR.Count > 0)
                {
                    MyDocsR[0].SelectedColor = true;
                    ListDocs.SelectedItem = MyDocsR[0];
                }
                OnPropertyChanged(nameof(MyDocsR));
                Config.OnProgress?.Invoke(1);
            });
        }
        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            if (IsVisScan) BarcodeScaner.CameraEnabled = false;
            if (!IsSoftKeyboard)
            {
#if ANDROID
            MainActivity.Key-= OnPageKeyDown;
#endif
            }
            if (!Config.IsFilterSave)
            {
                IsVisZKPO = false;
                ZKPOEntry.Text = string.Empty;
            }
        }

        void Progress(double pProgress) => MainThread.BeginInvokeOnMainThread(() => PB = pProgress);
        private async void OpenDoc(object sender, EventArgs e)
        {
            var s = sender as Grid;
            var vDoc = s.BindingContext as DocVM;
            if (vDoc != null)
            {
                if (vDoc.IsWithoutAcceptance)
                {
                    bool IsWithoutAcceptance = await DisplayAlert("Безакцептний прийом", "Додати товар безакцептно", "Безакцептно", "Попозиційно");
                    if(IsWithoutAcceptance) 
                    {
                        var r = await c.WithoutAcceptance(vDoc);
                        if (r?.State != 0) 
                            await DisplayAlert("Помилка", r?.TextError, "OK");
                        else
                        {
                            vDoc.State = 1;
                            db.SetStateDoc(vDoc);
                            var toast = Toast.Make($"Документ {vDoc.NumberDoc} успішно збережений");
                            _ = toast.Show();
                        }
                        return;
                    }
                }
                await Navigation.PushAsync(new DocItem(vDoc, TypeDoc));
            }
        }

        private void ZKPO(object sender, EventArgs e)
        {
            IsVisZKPO = !IsVisZKPO;
            if (IsVisZKPO) Dispatcher.Dispatch(() => ZKPOEntry.FocusForInput());
            else
            { 
                ZKPOEntry.Text = string.Empty;
                MyDocsR = Bl.SetColorType(db.GetDoc(TypeDoc));
            }
        }

        private void FilterDocs(object sender, EventArgs e)
        {
            if (ZKPOstr.Length > 2)
                MyDocsR = Bl.SetColorType(db.GetDoc(TypeDoc, null, ZKPOstr));
            if (MyDocsR.Count > 0)
            {
                MyDocsR[0].SelectedColor = true;
                ListDocs.SelectedItem = MyDocsR[0];
            }
        }

        private void TabBarCode(object sender, EventArgs e)
        {
            IsVisBarCode= !IsVisBarCode;
            BarcodeScaner.CameraEnabled = IsVisBarCode;
        }
        void BarCode(string pBarCode) { MyDocsR = Bl.SetColorType(db.GetDoc(TypeDoc, pBarCode, null));  }
        public void Dispose() {  Config.BarCode -= BarCode;  }
        private async void CreateDoc(object sender, EventArgs e)
        {
            CreatedDoc = null;
            if (IsVisCreateDoc)
            {
                await Navigation.PushAsync(new CreateDoc(TypeDoc, ActionCreatedDoc));               
            }
        }

        void ActionCreatedDoc(DocVM pCreatedDoc)
        {
            CreatedDoc = pCreatedDoc;
            Task.Delay(500);
            if (CreatedDoc != null) _= Navigation.PushAsync(new DocItem(CreatedDoc, TypeDoc));
        }
        /*private void UpDown(int key)
        {
            if (ZKPOEntry.IsFocused == false)
            {
                if (key == 2)
                {
                    if (Config.TypeScaner == eTypeScaner.PM550 || Config.TypeScaner == eTypeScaner.PM351 || Config.TypeScaner == eTypeScaner.PM84 || Config.TypeScaner == eTypeScaner.PM68) Up();
                    else if (Config.TypeScaner == eTypeScaner.Zebra || Config.TypeScaner == eTypeScaner.BitaHC61 || Config.TypeScaner == eTypeScaner.ChainwayC61 || Config.TypeScaner == eTypeScaner.MetapaceM_K4) Down();
                }
                else if (key == 8)
                {
                    if (Config.TypeScaner == eTypeScaner.PM550 || Config.TypeScaner == eTypeScaner.PM351 || Config.TypeScaner == eTypeScaner.PM84 || Config.TypeScaner == eTypeScaner.PM68) Down();
                    else if (Config.TypeScaner == eTypeScaner.Zebra || Config.TypeScaner == eTypeScaner.BitaHC61 || Config.TypeScaner == eTypeScaner.ChainwayC61 || Config.TypeScaner == eTypeScaner.MetapaceM_K4) Up();
                }
            }
        }*/
        private void Up()
        {
            var selectedItem = (DocVM)ListDocs.SelectedItem;
            if (selectedItem != null)
            {
                var selectedIndex = MyDocsR.IndexOf(selectedItem);
                if (selectedIndex > 0)
                {
                    MyDocsR[selectedIndex].SelectedColor = false;
                    MyDocsR[selectedIndex - 1].SelectedColor = true;
                    ListDocs.SelectedItem = MyDocsR[selectedIndex - 1];
                    ListDocs.ScrollTo(ListDocs.SelectedItem, ScrollToPosition.Center, false);
                }
                OnPropertyChanged(nameof(MyDocsR));
            }
        }
        private void Down()
        {
            var selectedItem = (DocVM)ListDocs.SelectedItem;
            if (selectedItem != null)
            {
                var selectedIndex = MyDocsR.IndexOf(selectedItem);

                if (selectedIndex < MyDocsR.Count - 1)
                {
                    MyDocsR[selectedIndex].SelectedColor = false;
                    MyDocsR[selectedIndex + 1].SelectedColor = true;
                    ListDocs.SelectedItem = MyDocsR[selectedIndex + 1];
                    ListDocs.ScrollTo(ListDocs.SelectedItem, ScrollToPosition.Center, false);
                }
                OnPropertyChanged(nameof(MyDocsR));
            }
        }
        private async void SelectKey()
        {
            var selectedItem = (DocVM)ListDocs.SelectedItem;
            if (selectedItem != null) await Navigation.PushAsync(new DocItem(selectedItem, TypeDoc));            
        }
              
        private void CameraView_OnDetectionFinished(object sender, BarcodeScanning.OnDetectionFinishedEventArg e)
        {
            if (e.BarcodeResults.Length > 0)
            {
                BarcodeScaner.PauseScanning = true;
                MyDocsR = Bl.SetColorType(db.GetDoc(TypeDoc, e.BarcodeResults[0].DisplayValue, null));
                Task.Run(async () => {
                    await Task.Delay(1000);
                    BarcodeScaner.PauseScanning = false;
                });
            }
        }
        
        private async void SaveDoc_ClickedAsync(object sender, EventArgs e)
        {
            if (sender is ImageButton IB)
            {
                var VM = IB.BindingContext as DocVM;
                var d = db.GetDocWares(VM, eTypeResult.OnlyInput, eTypeOrder.Scan);
                var r = await c.SendDocsDataAsync(VM, d);
                if (r?.State != 0) _ = DisplayAlert("Помилка", r.TextError, "OK");
                else
                {
                    db.SetStateDoc(VM);
                    VM.IsNeedSave = false;
                    VM.IsSaved = true;
                    var toast = Toast.Make($"Документ успішно збережений=>{r.TextError} {r.Data}");
                    _ = toast.Show();                    
                }
            }
        }
#if ANDROID
        public void OnPageKeyDown(Keycode keyCode, KeyEvent e)
        {
           switch (keyCode)
           {
            case Keycode.F1:
               ZKPO(null, EventArgs.Empty); 
               return;
            case Keycode.F2:
               Up(); 
               return;
            case Keycode.F3:
               SelectKey();
               return;
            case Keycode.F4:
               Down();
               return;
            case Keycode.F5:
               CreateDoc(null, null);
               return;
            default:
               return;
           }
         }        

#endif
    }
}