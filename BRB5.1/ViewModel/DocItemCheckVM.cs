using BL;
using BL.Connector;
using BRB5;
using BRB5.Model;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.Intrinsics.Arm;
using System.Windows.Input;

namespace BRB6.ViewModel
{
    class DocItemCheckVM : ObservableObject
    {
        ForMVVM ForMVVM;
        DB db => DB.Db;
        Connector c = ConnectorBase.GetInstance();
        private ObservableCollection<DocWaresEx> _wares = [];
        private bool _isLoading;
        private string _title = "Лист поповнень";
        public ICommand CloseMRDialogCommand { get; }
        public ObservableCollection<DocWaresEx> Wares
        {
            get => _wares;
            set => SetProperty(ref _wares, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public ICommand LoadCartCommand { get; }
        public event Action<DocWaresEx>? ScrollToItem;

        private DocWaresEx? _selectedWare;
        public DocWaresEx? SelectedWare
        {
            get => _selectedWare;
            set
            {
                if (_selectedWare != null)
                    _selectedWare.IsSelected = false;   // знімаємо підсвітку з попереднього

                SetProperty(ref _selectedWare, value);

                if (_selectedWare != null)
                    _selectedWare.IsSelected = true;    // вмикаємо на новому
            }
        }
        private bool _isMrDialogVisible;
        private decimal _mrQuantity;

        public bool IsMrDialogVisible
        {
            get => _isMrDialogVisible;
            set => SetProperty(ref _isMrDialogVisible, value);
        }

        public decimal MrQuantity
        {
            get => _mrQuantity;
            set => SetProperty(ref _mrQuantity, value);
        }
        DocId DId => new DocId() { NumberDoc = DateTime.Now.ToString("yyyyMMdd"), TypeDoc = 6 };
        public ICommand OpenDialogCommand { get; }
        public ICommand IncrementCommand { get; }
        public ICommand DecrementCommand { get; }
        public ICommand ConfirmMrCommand { get; }

        private bool _isImagePopupVisible;
        public bool IsImagePopupVisible
        {
            get => _isImagePopupVisible;
            set => SetProperty(ref _isImagePopupVisible, value);
        }

        private DocWaresEx? _popupWare;
        public DocWaresEx? PopupWare
        {
            get => _popupWare;
            set => SetProperty(ref _popupWare, value);
        }

        private string _popupImageUrl = string.Empty;
        public string PopupImageUrl
        {
            get => _popupImageUrl;
            set => SetProperty(ref _popupImageUrl, value);
        }

        public ICommand OpenImagePopupCommand { get; }
        public ICommand CloseImagePopupCommand { get; }
        public DocItemCheckVM( ForMVVM pForMVVM)
        {
            ForMVVM = pForMVVM;
            LoadCartCommand = new Command(async () => await LoadCartAsync());
            OpenDialogCommand = new Command<DocWaresEx>(OpenDialog);
            IncrementCommand = new Command(() => MrQuantity++);
            DecrementCommand = new Command(() => { if (MrQuantity > 0) MrQuantity--; });
            ConfirmMrCommand = new Command(ConfirmDialog);
            OpenImagePopupCommand = new Command<DocWaresEx>(OpenImagePopup);
            CloseImagePopupCommand = new Command(() => IsImagePopupVisible = false);
            LoadSampleData();
            CloseMRDialogCommand = new RelayCommand(() =>
            {
                IsMrDialogVisible = false;
            });
        }
        private void OpenDialog(DocWaresEx? item)
        {
            if (item is null) return;
            _selectedWare = item;
            MrQuantity = item.InputQuantity >= 0 ? item.InputQuantity : 0;
            IsMrDialogVisible = true;
        }

        private void ConfirmDialog()
        {
            if (_selectedWare is null) return;
            _selectedWare.InputQuantity = MrQuantity;

            if (_selectedWare.InputQuantity >= 0) _selectedWare.Quantity = _selectedWare.InputQuantity;
            _selectedWare.OnPropertyChanged("IsInputQuantity");
            //db.ReplaceDocWares(new DocWares(new DocWaresId(DId, _selectedWare.CodeWares)) { Quantity= _selectedWare .Quantity},true);
            //Save(_selectedWare);
            SelectedWare = null;
            IsMrDialogVisible = false;
        }
        void Save(DocWares pDW) => db.ReplaceDocWares(new DocWares(new DocWaresId(pDW, pDW.CodeWares)) {Quantity = pDW.InputQuantity }, true);
        
        private void LoadSampleData()
        {
            var xx = db.GetDocWares(DId, eTypeResult.All, eTypeOrder.Name);
            foreach (var el in xx)
            {
                el.Quantity = el.IsInputQuantityInDB ? el.InputQuantity : el.QuantityOrder;                
                el.InputQuantity = -1;
                el.OnAutoSave = Save;
            }
            Wares = new ObservableCollection<DocWaresEx>(xx);
        }

        public void BarCode(string pBarCode)
        {
            var pb = c.ParsedBarCode(pBarCode, false);
            var r=db.GetCodeWares(pb);
            if (r.CodeWares != 0)
            {
                var item = Wares.FirstOrDefault(w => w.CodeWares == r.CodeWares);
                if (item != null)
                {
                    SelectedWare = item;
                    ScrollToItem?.Invoke(item);
                }
                else
                {
                    ForMVVM.DisplayAlert("", "Даної позиції немає в листі поповнення", "OK");
                }
            }
            else
            {
                ForMVVM.DisplayAlert("", "Даний штрихкод відсутній в базі", "OK");
            }
        }
        private void OpenImagePopup(DocWaresEx? item)
        {
            if (item is null) return;
            PopupWare = item;
            PopupImageUrl = Config.ApiUrl1 + $"Wares/{item.CodeWares}.png";
            IsImagePopupVisible = true;
        }
        private async Task LoadCartAsync()
        {
            DocVM D = new() { TypeDoc = 6, NumberDoc = DateTime.Now.ToString("yyyyMMdd") };
            if (IsLoading) return;
            try
            {
                IsLoading = true;
                var d = db.GetDocWares(D, eTypeResult.OnlyInput, eTypeOrder.Scan);
                var Res=await c.SendDocsDataAsync(D ,d);
                if(Res.Success)
                {
                    db.DelDocData(D);
                    LoadSampleData();
                }
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
