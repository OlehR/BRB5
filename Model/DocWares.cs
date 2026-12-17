using SQLite;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace BRB5.Model
{
    public class DocWaresId : DocId
    {
        public DocWaresId() { }
        public DocWaresId(DocWaresId pDW) : base(pDW)
        {
            //TypeDoc = pDW.TypeDoc;
            //NumberDoc = pDW.NumberDoc;
            OrderDoc = pDW.OrderDoc;
            CodeWares = pDW.CodeWares;
            Quantity = pDW.Quantity;
        }

        public DocWaresId(DocId pDocId,long pCodeWares=0) : base(pDocId)
        {
            CodeWares = pCodeWares;
        }

        /// <summary>
        /// порядок по порядку в документі
        /// </summary>
        public int OrderDoc { get; set; }
        public long CodeWares { get; set; }
        public string QuantityStr { set { Quantity = Convert.ToDecimal(value); } }

        private decimal _Quantity;
        public decimal Quantity { get { return _Quantity; } set { _Quantity = value; OnPropertyChanged(nameof(Quantity)); } }
    }
    public class DocWares: DocWaresId
    {
        public Action<DocWares> OnAutoSave { get; set; }
        public DocWares() { }
        public DocWares(DocWares pDW) {
            TypeDoc=pDW.TypeDoc;
            NumberDoc = pDW.NumberDoc;
            OrderDoc = pDW.OrderDoc;
            CodeWares = pDW.CodeWares;
            Quantity = pDW.Quantity;
            QuantityOld = pDW.QuantityOld;
            CodeReason = pDW.CodeReason;
                }
        public DocWares(DocWaresId pDW) : base(pDW)
        {
        }
        private decimal _QuantityOld;
        public decimal QuantityOld { get { return _QuantityOld; } set { _QuantityOld = value; OnPropertyChanged(nameof(QuantityOld)); } }
        //public string QuantityOldStr { set { _QuantityOld = Convert.ToDecimal(value); } }

        private decimal _InputQuantity;       
        public decimal InputQuantity { get { return _InputQuantity; } set { _InputQuantity = value; if(InputQuantity>=0) OnAutoSave?.Invoke(this); OnPropertyChanged(nameof(InputQuantity)); /*OnPropertyChanged(nameof(IsInputQuantity));*/ OnPropertyChanged(nameof(Scaned)); OnPropertyChanged(nameof(GetBackgroundColorDocWares)); } }
        //public string InputQuantityStr { private get { return _InputQuantity.ToString(); } set { 
        //        _InputQuantity = Convert.ToDecimal(value); } }

        /// <summary>
        /// якщо кількість отримали з DocWares  (потрібно для випадку 0)
        /// </summary>
        [JsonIgnore]
        public bool IsInputQuantityInDB { get; set; }
        [JsonIgnore]
        public bool IsInputQuantity { get { return InputQuantity >= 0 || IsInputQuantityInDB; } set {
                if (InputQuantity == Quantity && value) return;
                if (value) InputQuantity = Quantity; else { InputQuantity = -1; OnAutoSave?.Invoke(this);}
                OnPropertyChanged(nameof(RowColor)); } }
        public int CodeReason { get; set; }
        public DateTime ExpirationDate { get; set; }
        public DateTime DTInsert { get; set; }
        public int Scaned { get { return InputQuantity >= 0 ? 2 : 0; } set { OnPropertyChanged(nameof(GetBackgroundColorDocWares)); } }
        public string GetBackgroundColorDocWares
        {
            get
            {
                switch (Scaned)
                {
                    case 2:
                        return "#c4ffc4";
                    case 1:
                        return "#ffdd8a";
                    default:
                        return "#ffffff";
                }
            }
        }

        private bool _isSelected;
        public bool IsSelected { get => _isSelected;  set  { _isSelected = value;  OnPropertyChanged(nameof(RowColor)); OnPropertyChanged(nameof(IsSelected)); }
        }
        public string RowColor
        {
            get
            {
                if (_isSelected) return "#EDE7F6";
                if (IsInputQuantity) return "#F0F0F0";
                return "#FFFFFF";
            }
        }
    }
}
