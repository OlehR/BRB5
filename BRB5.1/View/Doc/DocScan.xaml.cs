using BL;
using BL.Connector;
using BRB5.Model;
using System.Collections.ObjectModel;
using BRB5;
using BarcodeScanning;


#if ANDROID
using Android.Views;
#endif

namespace BRB6.View
{
    public partial class DocScan
    {
        private ObservableCollection<DocWaresEx> _ListWares;
        public ObservableCollection<DocWaresEx> ListWares { get { return _ListWares; } set { _ListWares = value; OnPropertyChanged(nameof(ListWares)); } }

        DocWaresEx _ScanData;
        public DocWaresEx ScanData { get { return _ScanData; } set { _ScanData = value; OnPropertyChanged(nameof(ScanData)); OnPropertyChanged(nameof(HasScanData)); } }
        public bool HasScanData => ScanData != null;
        protected DB db => DB.Db;
        private Connector c;
        BL.BL Bl = BL.BL.GetBL();
        public TypeDoc TypeDoc { get; set; }
        public int OrderDoc { get; set; }
        public bool IsSoftKeyboard { get { return Config.IsSoftKeyboard; } }
        public bool IsVisScan { get { return Config.IsVisScan; } }
        public bool IsViewReason { get { return TypeDoc.IsViewReason; } }
        public bool IsShowPlan { get { return !TypeDoc.IsNotViewPlanF4; } }
        private DocVM DocId;
        private bool _IsVisQ = false;
        public bool IsVisQ { get { return _IsVisQ; } set { _IsVisQ = value; OnPropertyChanged(nameof(IsVisQ)); } }
        private bool _IsVisQOk = false;
        public bool IsVisQOk { get { return _IsVisQOk; } set { _IsVisQOk = value; OnPropertyChanged(nameof(IsVisQOk)); } }
        public bool IsShowAddAuto { get; set; }
        bool _IsAddAuto;
        public bool IsAddAuto { get { return _IsAddAuto; } set { _IsAddAuto = value; OnPropertyChanged(nameof(IsAddAuto)); OnPropertyChanged(nameof(InputQuantity)); OnPropertyChanged(nameof(IsNotAddAuto)); } }

        // Оновлюємо властивість InputQuantity, щоб вона повертала null, якщо значення 0 (для відображення плейсхолдера)
        public decimal? InputQuantity
        {
            get
            {
                if (IsAddAuto) return 1;
                if (ScanData == null || ScanData.InputQuantity == 0) return null;
                return ScanData.InputQuantity;
            }
            set
            {
                if (ScanData != null && value != null) ScanData.InputQuantity = value ?? 0;
                OnPropertyChanged(nameof(InputQuantity));
            }
        }
        public bool IsNotAddAuto => !IsAddAuto;

        private string _DisplayQuestion;
        public string DisplayQuestion { get { return _DisplayQuestion; } set { _DisplayQuestion = value; OnPropertyChanged(nameof(DisplayQuestion)); } }
        private string TempBarcode;
        public IEnumerable<BRB5.Model.DB.Reason> Reason { get; set; }

        //private Grid _selectedGrid; 
        private List<BRB5.Model.DB.Reason> Reasons = new();
        private BRB5.Model.DB.Reason _defaultReason = new BRB5.Model.DB.Reason { CodeReason = 0, NameReason = "— без причини —" };
        private BRB5.Model.DB.Reason _selectedReason;
        public BRB5.Model.DB.Reason SelectedReason { get => _selectedReason; set { if (_selectedReason != value) { _selectedReason = value; OnPropertyChanged(nameof(SelectedReason)); } } }
        // Додаємо властивості для керування видимістю елементів
        public bool IsNotSim23 => Config.LocalCompany != eCompany.Sim23;
        public bool IsOldPanelVisible => Config.IsVisF_Keys;
        CameraView BarcodeScaner;
        //ZXingScannerView zxing;
        private ObservableCollection<DocWaresEx> _originalListWares;

        private decimal RestQuantity { get; set; } = 0;
        public DocScan(DocVM pDocId, TypeDoc pTypeDoc = null)
        {
            IsShowAddAuto = pTypeDoc.IsAddAuto;
            InitializeComponent();
            DocId = pDocId;
            TypeDoc = pTypeDoc != null ? pTypeDoc : Config.GetDocSetting(pDocId.TypeDoc);
            c = ConnectorBase.GetInstance();
            var tempListWares = db.GetDocWares(pDocId, eTypeResult.OnlyInput, eTypeOrder.Scan);
            if (tempListWares.Any())
                foreach (var t in tempListWares) { t.Ord = -1; }
            _originalListWares = tempListWares == null ? new ObservableCollection<DocWaresEx>() : new ObservableCollection<DocWaresEx>(tempListWares);
            ListWares = new ObservableCollection<DocWaresEx>(_originalListWares);

            if (ListWares.Any())
            {
                CollectionViewWares.SelectedItem = ListWares[0];
                OrderDoc = ListWares.Max(el => el.OrderDoc);
            }
            else OrderDoc = 0;
            NavigationPage.SetHasNavigationBar(this, Config.IsShowNavigationBar);

            Reason = db.GetReason(TypeDoc.LevelReason, true);
            _defaultReason = Reason.FirstOrDefault(r => r.CodeReason == 0);
            if (_defaultReason == null) _defaultReason = new BRB5.Model.DB.Reason { CodeReason = 0, NameReason = "— без причини —" };
            PopulateReasonOptions();

            this.BindingContext = this;
        }

        private void HandBarCode(object sender, EventArgs e) => BarCode(inputBarCode.Text, true);
        void BarCode(string pBarCode) => BarCode(pBarCode, false);
        void BarCode(string pBarCode, bool IsHandInput)
        {
            ScanData = db.GetScanData(DocId, c.ParsedBarCode(pBarCode, IsHandInput));
            FindWareByBarCodeAsync(pBarCode);
            if (ScanData != null)
            {
                ScanData.BarCode = pBarCode;
                ReasonPicker.SelectedItem = _defaultReason;

                if (ScanData.QuantityBarCode > 0) ScanData.InputQuantity = ScanData.QuantityBarCode;
                else inputQ.Text = "";

                bool needsConfirmation = !ScanData.IsRecord &&
                    (TypeDoc.TypeControlQuantity == eTypeControlDoc.Ask || TypeDoc.TypeControlQuantity == eTypeControlDoc.Control);

                var targetInputType = ScanData.CodeUnit == Config.GetCodeUnitWeight ? eEntryInputType.Decimal : eEntryInputType.Integer;
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    inputQ.InputType = targetInputType;
                    if (!needsConfirmation)
                    {
                        inputBarCode.IsReadOnly = true;
                        if (!IsAddAuto)
                            inputQ.FocusForInput();
                    }
                });
                //AddWare();
            }
            if (IsAddAuto && ScanData != null)
            {
                if (ScanData.InputQuantity == 0) ScanData.InputQuantity = 1;
                AddWare();
            }
            OnPropertyChanged(nameof(InputQuantity));
        }
        public void Dispose() { Config.BarCode -= BarCode; }
        private async void AddWare()
        {
            if (ScanData?.InputQuantity > 0)
            {
                if (TypeDoc.TypeControlQuantity == eTypeControlDoc.Control && ScanData.BeforeQuantity + ScanData.InputQuantity * ScanData.Coefficient > ScanData.QuantityMax && ScanData.QuantityMax > 0)
                {
                    await DisplayAlert("Перевищено ліміт по позиції", $"{ScanData.NameWares}\nМаксимальна кількість: {ScanData.QuantityMax}\nВже додано: {ScanData.BeforeQuantity}\nСпроба додати: {ScanData.InputQuantity * ScanData.Coefficient}", "Ok");
                    return;
                }

                // Контроль залишків при додаванні
                if (TypeDoc.IsControlRest)
                {
                    decimal availableRest = RestQuantity - ScanData.BeforeQuantity;

                    if (ScanData.InputQuantity > availableRest)
                    {
                        await DisplayAlert("Недостатньо залишку",
                            $"{ScanData.NameWares}\n" +
                            $"Залишок на складі: {RestQuantity}\n" +
                            $"Вже в документі: {ScanData.BeforeQuantity}\n" +
                            $"Доступно до додавання: {(ScanData?.InputQuantity > 0 ? availableRest : 0)}\n" +
                            $"Спроба додати: {ScanData.InputQuantity}",
                            "Продовжити редагування");
                        return;
                    }
                }

                ScanData.Quantity = ScanData.InputQuantity * ScanData.Coefficient;
                ScanData.OrderDoc = ++OrderDoc;
                ScanData.Ord = -1;
                ScanData.NameReason = Reason.FirstOrDefault(r => r.CodeReason == ScanData.CodeReason)?.NameReason ?? "";
                if (db.ReplaceDocWares(ScanData))
                {
                    ScanData.InputQuantity = ScanData.Quantity;
                    ScanData.Coefficient = 1;
                    ListWares.Insert(0, ScanData);
                    foreach (var ware in ListWares)
                    {
                        if (ware.CodeWares == ScanData.CodeWares) ware.Ord = -1;
                    }
                    CollectionViewWares.SelectedItem = ListWares[0];
                    if (!IsAddAuto)
                        ScanData = null;
                    InputQuantity = 0;
                    ReasonPicker.SelectedItem = _defaultReason;
                }
                inputBarCode.IsReadOnly = false;
                inputQ.Unfocus();
                inputBarCode.FocusOnHardKeyboard();

                RestQuantity = 0;
            }
        }

        private void ClearCurrentScan()
        {
            ScanData = null;
            RestQuantity = 0;
            InputQuantity = 0;
            inputQ.Text = "";
            inputBarCode.IsReadOnly = false;
            inputQ.Unfocus();
            inputBarCode.FocusOnHardKeyboard();
        }

        private void UnfocusedInputQ(object sender, FocusEventArgs e)
        {
            if (ScanData != null && !IsAddAuto)
            {
                if (!inputQ.IsFocused && ScanData.InputQuantity == 0)
                {
                    inputBarCode.IsReadOnly = true;
                    Dispatcher.Dispatch(() => inputQ.FocusForInput());
                }
                //else
                //    AddWare();
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (IsVisScan)
            {
                BarcodeScaner = Helper.GetCameraView(true);
                BarcodeScaner.OnDetectionFinished += CameraView_OnDetectionFinished;
                GridZxing.Children.Add(BarcodeScaner);
            }
            else Config.BarCode = BarCode;
            if (!IsSoftKeyboard)
            {
#if ANDROID
                MainActivity.Key += OnPageKeyDown;
#endif
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            if (!IsSoftKeyboard)
            {
#if ANDROID
                MainActivity.Key -= OnPageKeyDown;
#endif
            }

            if (IsVisScan) BarcodeScaner.CameraEnabled = false;
        }

        public async void FindWareByBarCodeAsync(string BarCode)
        {
            if (ScanData == null)
            {
                await DisplayAlert("Товар не знайдено", "Даний штрихкод => " + BarCode + " відсутній в базі", "Ok");
            }
            else
            {
                if (!ScanData.IsRecord)
                {
                    if (TypeDoc.TypeControlQuantity == eTypeControlDoc.Ask)
                    {
                        bool addItem = await DisplayAlert("Додати відсутній товар?", ScanData.NameWares, "Ok", "Cancel");
                        TempBarcode = BarCode;
                        if (addItem)
                        {
                            ScanData.IsRecord = true;
                            ScanData.QuantityMax = decimal.MaxValue;
                            FindWareByBarCodeAsync(TempBarcode);
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                inputBarCode.IsReadOnly = true;
                                if (!IsAddAuto)
                                    inputQ.FocusForInput();
                            });
                        }
                        else ClearCurrentScan();
                        return;
                    }
                    if (TypeDoc.TypeControlQuantity == eTypeControlDoc.Control)
                    {
                        await DisplayAlert("Товар відсутній в документі", ScanData.NameWares, "Ok");
                        ClearCurrentScan();
                        return;
                    }
                }

                // Контроль залишків при пошуку/скануванні
                if (TypeDoc.IsControlRest)
                {
                    var restResult = await c.GetRest(TypeDoc, Config.CodeWarehouse, ScanData.CodeWares);
                    RestQuantity = restResult?.Data ?? 0;

                    if (RestQuantity <= 0)
                    {
                        await DisplayAlert("Відсутні залишки", $"Товар: {ScanData.NameWares}\nЗалишок на складі відсутній.", "Ok");
                        ClearCurrentScan();
                        return;
                    }
                }

                ScanData.BeforeQuantity = Bl.CountBeforeQuantity(ScanData.CodeWares, ListWares);

                if (TypeDoc.IsSimpleDoc)
                {
                    if (ScanData.BeforeQuantity > 0)
                    {
                        await DisplayAlert("Вже добавлено в документ!", ScanData.NameWares, "Ok");
                        return;
                    }
                }
            }
        }
        
        private void Reset(object sender, EventArgs e)
        {
            Bl.Reset(ScanData, ListWares);
            ClearCurrentScan();
        }
        private void ResetAndAdd(object sender, EventArgs e)
        {
            Bl.Reset(ScanData, ListWares);
            AddWare();
        }

        private void CalcQuantity(object sender, TextChangedEventArgs e)
        {
            if (ScanData != null)
                ScanData.Quantity = ScanData.InputQuantity * ScanData.Coefficient;
        }

        private void Up(object sender, EventArgs e)
        {
            var selectedItem = (DocWaresEx)CollectionViewWares.SelectedItem;
            if (selectedItem != null)
            {
                var selectedIndex = ListWares.IndexOf(selectedItem);
                if (selectedIndex > 0)
                {
                    CollectionViewWares.SelectedItem = ListWares[selectedIndex - 1];
                    CollectionViewWares.ScrollTo(CollectionViewWares.SelectedItem, position: ScrollToPosition.Center, animate: false);
                }
                OnPropertyChanged(nameof(ListWares));
            }
        }

        private void Down(object sender, EventArgs e)
        {
            var selectedItem = (DocWaresEx)CollectionViewWares.SelectedItem;
            if (selectedItem != null)
            {
                var selectedIndex = ListWares.IndexOf(selectedItem);

                if (selectedIndex < ListWares.Count - 1)
                {
                    CollectionViewWares.SelectedItem = ListWares[selectedIndex + 1];
                    CollectionViewWares.ScrollTo(CollectionViewWares.SelectedItem, position: ScrollToPosition.Center, animate: false);
                }
                OnPropertyChanged(nameof(ListWares));
            }
        }

        private void AddAuto(object sender, EventArgs e) => IsAddAuto = !IsAddAuto;

        private void CameraView_OnDetectionFinished(object sender, OnDetectionFinishedEventArg e)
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

        private void CompletedInputQ(object sender, EventArgs e) { AddWare(); }

        /*private void PopulateReasonOptions()
        {
            ReasonOptions.Children.Clear();
            ReasonOptions.RowDefinitions.Clear();
            ReasonOptions.ColumnDefinitions.Clear();

            // Define two columns
            ReasonOptions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ReasonOptions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int row = 0, column = 0;

            if (Reason == null) return;

            foreach (var reason in Reason)
            {
                var reasonGrid = new Grid
                {
                    Margin = new Thickness(5),
                    Padding = new Thickness(5),
                    BackgroundColor = Color.FromArgb("#E0E0E0"),
                    BindingContext = reason
                };

                var reasonLabel = new Label
                {
                    Text = reason.NameReason,
                    FontSize = Device.GetNamedSize(NamedSize.Medium, typeof(Label)),
                    HorizontalOptions = LayoutOptions.CenterAndExpand,
                    VerticalOptions = LayoutOptions.CenterAndExpand
                };

                reasonGrid.Children.Add(reasonLabel);
                reasonGrid.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(() => OnReasonTapped(reasonGrid))
                });

                // Add a new row definition if needed
                if (column == 0)
                {
                    ReasonOptions.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                ReasonOptions.Children.Add(reasonGrid);
                Grid.SetRow(reasonGrid, row);
                Grid.SetColumn(reasonGrid, column);

                column++;
                if (column >= 2)
                {
                    column = 0;
                    row++;
                }
            }
        }
        */
        /*private void OnReasonTapped(Grid selectedGrid)
        {
            var reason = (BRB5.Model.DB.Reason)selectedGrid.BindingContext;

            if (_selectedGrid == selectedGrid)
            {
                // Deselect the currently selected grid
                selectedGrid.BackgroundColor = Color.FromArgb("#E0E0E0");
                _selectedGrid = null;
                if (ScanData != null)
                {
                    ScanData.CodeReason = 0; // Set to 0 when deselected
                }
            }
            else
            {
                // Reset the background color of the previously selected grid
                if (_selectedGrid != null)
                {
                    _selectedGrid.BackgroundColor = Color.FromArgb("#E0E0E0");
                }

                // Highlight the newly selected grid
                selectedGrid.BackgroundColor = Color.FromArgb("#FFD700");
                _selectedGrid = selectedGrid;
                if (ScanData != null)
                {
                    ScanData.CodeReason = reason.CodeReason; // Set to the selected reason's CodeReason
                }
            }
        }
        */

        private void PopulateReasonOptions()
        {
            Reasons.Clear();
            Reasons.Add(_defaultReason);
            foreach (var r in Reason.Where(r => r.CodeReason != 0))
                Reasons.Add(r);

            ReasonPicker.ItemsSource = Reasons;
            ReasonPicker.SelectedItem = _defaultReason;
        }

        private void OnReasonPickerHandlerChanged(object sender, EventArgs e)
        {
#if ANDROID
            if (ReasonPicker.Handler?.PlatformView is Android.Views.View nativeView)
            {
                nativeView.Focusable = false;
                nativeView.FocusableInTouchMode = false;
            }
#endif
        }

        private void ReasonPicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ReasonPicker.SelectedItem is BRB5.Model.DB.Reason selectedReason && ScanData != null)
            {
                if (selectedReason.CodeReason == 0 && DocId.CodeReason == 1) ScanData.CodeReason = -1;
                else ScanData.CodeReason = selectedReason.CodeReason;
            }

            if (ScanData != null && !IsAddAuto)
                Dispatcher.Dispatch(() => inputQ.FocusForInput());
        }

        private void OnListViewWaresItemTapped(object sender, TappedEventArgs e)
        {
            if (ScanData == null) return;

            if (ListWares.Count == _originalListWares.Count)
            {
                ListWares = new ObservableCollection<DocWaresEx>(_originalListWares.Where(w => w.CodeWares == ScanData.CodeWares));
            }
            else
            {
                ListWares = new ObservableCollection<DocWaresEx>(_originalListWares);
            }

            OnPropertyChanged(nameof(ListWares));
        }
#if ANDROID
        public void OnPageKeyDown(Keycode keyCode, KeyEvent e)
        {
            switch (keyCode)
            {
                case Keycode.F1:
                    Reset(null, EventArgs.Empty);
                    return;
                case Keycode.F2:
                    Up(null, EventArgs.Empty);
                    return;
                case Keycode.F3:
                    Down(null, EventArgs.Empty);
                    return;
                case Keycode.F4:
                    AddAuto(null, EventArgs.Empty);
                    return;
                case Keycode.F8:
                    ResetAndAdd(null, EventArgs.Empty);
                    return;
                default:
                    return;
            }
        }

#endif
    }
    public class ZeroToNullConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null) return null;

            if (decimal.TryParse(value.ToString(), out decimal d))
            {
                // Якщо значення 0, повертаємо null, щоб показати Placeholder ("К-сть")
                if (d == 0) return null;

                return d.ToString(System.Globalization.CultureInfo.CurrentCulture);
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            string text = value as string;
            if (string.IsNullOrWhiteSpace(text)) return 0m;
            if (text == "0" || text.EndsWith(".") || text.EndsWith(","))
            {
                return Binding.DoNothing;
            }
            string normalized = text.Replace(',', '.');

            if (decimal.TryParse(normalized, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal result))
            {
                return result;
            }

            return 0m;
        }
    }
}
