using BL;
using BL.Connector;
using BRB5;
using BRB5.Model;
using System.Collections.ObjectModel;

namespace BRB6.View
{
    public partial class ManualInput
    {
        private readonly TypeDoc TypeDoc;
        private DocVM Doc;
        private Connector c = ConnectorBase.GetInstance();
        DB db => DB.Db;
        public int OrderDoc { get; set; }
        public bool IsSoftKeyboard { get { return Config.IsSoftKeyboard; } }
        public ObservableCollection<DocWaresEx> DocWares { get; set; } = new ObservableCollection<DocWaresEx>();
        private readonly HashSet<CustomEntry> _rowEntries = [];
        private DocWaresEx _pendingFocusItem;
        public ManualInput (DocVM pDoc, TypeDoc pTypeDoc)
        {
            TypeDoc = pTypeDoc;
            Doc = pDoc;
            var r = db.GetDocWares(Doc, eTypeResult.All, eTypeOrder.Scan);
            if (r != null && r.Count() > 0)
            {
                IEnumerable<DocWaresEx> filtered;

                if (Doc.CodeReason == 1)
                {
                    filtered = r.Where(x => x.QuantityOrder != 0 && x.CodeReason == -1);
                }
                else
                {
                    filtered = r.Where(x => x.QuantityOrder != 0 || x.InputQuantity != 0);
                }

                foreach (var item in filtered)
                {
                    item.QuantityOld = item.InputQuantity;
                    DocWares.Add(item);
                }

                OrderDoc = r.Max(el => el.OrderDoc);
            }
            BindingContext = this;
            InitializeComponent();
        }       

        private void OnQuantityEntryHandlerChanged(object sender, EventArgs e)
        {
            if (sender is CustomEntry entry)
            {
                if (entry.Handler != null)
                {
                    _rowEntries.Add(entry);
                    TryFocusPending(entry);
                }
                else
                {
                    _rowEntries.Remove(entry);
                }
            }
        }

        private void OnQuantityEntryBindingContextChanged(object sender, EventArgs e)
        {
            if (sender is CustomEntry entry && entry.Handler != null)
                TryFocusPending(entry);
        }

        private void TryFocusPending(CustomEntry entry)
        {
            if (_pendingFocusItem != null && ReferenceEquals(entry.BindingContext, _pendingFocusItem))
            {
                _pendingFocusItem = null;
                Dispatcher.Dispatch(() => entry.FocusForInput());
            }
        }

        private void OnQuantityCompleted(object sender, EventArgs e)
        {
            Save(sender, e);

            if (sender is Entry entry && entry.BindingContext is DocWaresEx current)
            {
                int nextIndex = DocWares.IndexOf(current) + 1;
                if (nextIndex > 0 && nextIndex < DocWares.Count)
                {
                    var nextItem = DocWares[nextIndex];
                    var nextEntry = FindEntryForItem(nextItem);

                    if (nextEntry != null)
                    {
                        _pendingFocusItem = null;
#if IOS
                        nextEntry.FocusForInput();
#else
                        Dispatcher.Dispatch(() => nextEntry.FocusForInput());
#endif
                        ListWares.ScrollTo(nextItem, position: ScrollToPosition.MakeVisible, animate: false);
                    }
                    else
                    {
                        _pendingFocusItem = nextItem;
                        ListWares.ScrollTo(nextItem, position: ScrollToPosition.MakeVisible, animate: false);
                    }
                }
            }
        }

        private CustomEntry FindEntryForItem(DocWaresEx item)
            => _rowEntries.FirstOrDefault(x => ReferenceEquals(x.BindingContext, item));

        private void Save(object sender, EventArgs e)
        {
            if (sender is Entry entry)
            {
                var w = entry.BindingContext as DocWaresEx;
                if (w.QuantityOld != w.InputQuantity)
                {
                    w.Quantity = w.InputQuantity;
                    w.QuantityOld = w.InputQuantity;
                    w.OrderDoc = ++OrderDoc;
                    db.ReplaceDocWares(w, true);
                }
            }
        }
    }
}