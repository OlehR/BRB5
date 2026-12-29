using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace BRB5
{
    public enum eKindDoc { NotDefined=0, Normal=1, Simple=2, PriceCheck=3, RaitingDoc=4, RaitingTempate=5, RaitingTemplateCreate=6, PlanCheck=7, ExpirationDate=8, LotsCheck=9, Lot=10, NormalNoEdit=11,DocCheck=12,ScanBarCode=13}
    public enum eGroup { NotDefined, Price,Doc,Raiting, FixedAssets, СollectionOfGoods, Lot, ExpirationDate }
    public enum eTypeReplenishment {None/*Відсутне*/,Input /*Вручну*/,Auto /* Проставляємо 1*/ }
    public class TypeDoc : INotifyPropertyChanged
    {
        public eGroup Group {  get; set; }
        public int CodeDoc { get; set; }
        public eKindDoc KindDoc { get; set; } = eKindDoc.Normal;
        public string NameDoc { get; set; }
        //public string NameClass { get { return $"{}_{CodeDoc}"}; }
        /// <summary>
        /// Як реагувати коли сканується товар, відсутній в документі (Control, Ask, NoControl)
        /// </summary>
        public eTypeControlDoc TypeControlQuantity { get; set; } = eTypeControlDoc.NoControl;
        
        /// <summary>
        /// Шукати документ по штрихкоду
        /// </summary>
        public bool IsFindBarCode { get; set; } = false;
        int _LevelReason = 0;
        /// <summary>
        /// Код причини в довіднику
        /// </summary>
        public int LevelReason { get { return _LevelReason == 0 ? (int)KindDoc : _LevelReason; } set { _LevelReason = value; } }
        /// <summary>
        /// Показувати причину( бій брак тощо)
        /// </summary>
        public bool IsViewReason { get; set; } = false;
        /// <summary>
        /// Показувати причину в шапці документа.
        /// </summary>
        public bool IsViewReasonHead { get; set; } = false;
       /* /// <summary>
        /// Показувати планові(фактичні) показники.
        /// </summary>
        public bool IsViewPlan { get; set; } = false;*/
        /// <summary>
        /// Показувати користувача в списку.
        /// </summary>
        public bool IsShowUser { get; set; } = true;
        /// <summary>
        /// 1 - стандартна, 2 - 7-23 Лоти.
        /// </summary>
        public int TypeColor { get; set; } = 1;
        /// <summary>
        /// Скільки днів дивитись документи До і Після сьогодня.
        /// </summary>
        public int DayBefore { get; set; } = 2;
        public int DayAfter { get; set; } = 5;
        /// <summary>
        /// Чи показувати реквізити розхідного документа
        /// </summary>
        public bool IsViewOut { get; set; } = false;
        /// <summary>
        /// Чи можна повторно зберігати документ
        /// </summary>
        public bool IsMultipleSave { get; set; } = true;
        /// <summary>
        /// Передавати в 1с лише проскановані позиції чи і непроскановані з 0 кількістю.
        /// </summary>
        public bool IsSaveOnlyScan { get; set; } = true;
        /// <summary>
        /// Дозволяти в документ добавляти позиції з 0 кількістю (для мініревізій)
        /// </summary>
        public bool IsAddZero { get; set; } = false;
        /// <summary>
        /// Документ з назвою і штрихкодом в табличній частині
        /// </summary>
        public bool IsSimpleDoc { get; set; } = false;
        /// <summary>
        /// Код API для документа (723 -(0-2)
        /// </summary>
        public int CodeApi { get; set; } = 0;
        /// <summary>
        /// Якщо -1 використовуємо CodeApi , інакше цей код для збереження документа
        /// </summary>
        public int CodeApiSave { get; set; } = -1;
        //public bool IsCreateNewDoc { get; set; } = false;
        //public bool IsViewOPKO = false;
        public eTypeReplenishment TypeReplenishment { get; set; } = eTypeReplenishment.None;
        public bool IsVisible { get; set; } = true;
        /// <summary>
        /// Чи використовувати лише HTTP  для отримання списку документів.
        /// </summary>
        public bool IsOnlyHttp { get; set; } = false;
        /// <summary>
        /// Звязаний документ Коли створюється документ на основі іншого
        /// </summary>
        public int LinkedCodeDoc { get; set; } = 0;
        /// <summary>
        /// Чи показувати акт розбіжності
        /// </summary>
        public bool IsViewAct { get; set; } = false;

        public eTypeCreateDoc TypeCreateDoc { get; set; } = eTypeCreateDoc.NotDefined;
        /// <summary>
        /// Не показувати планову кількість в режимі F4
        /// </summary>
        public bool IsNotViewPlan { get; set; } = false;

        public bool IsNotViewPlanF4 { get; set; } = false;
        /// <summary>
        /// Чи дозволяти введення дати та номера розхідної в приході
        /// </summary>
        public bool IsViewInputDateDoc { get; set; } = false;
        /// <summary>
        /// Видалення з DocWaesSample та DocWaes після відправки документа  
        /// </summary>
        public bool IsDelAfterSend { get; set; } = false;
        /// <summary>
        /// Автодобавлення +1 шт  при скануванні товару
        /// </summary>
        public bool IsAddAuto { get; set; } = false;
        /// <summary>
        /// Для прайсчекера - чи дозволяти сканувати товар з OffLine
        /// </summary>
        public bool IsOffLine { get; set; } = false;
        public bool IsControlRest { get; set; } = false;

        private string _notSaveDoc;
        /// <summary>
        /// Текст для індикатора (наприклад, "12" або "23/30")
        /// </summary>
        public string NotSaveDoc
        {
            get => _notSaveDoc;
            set
            {
                if (_notSaveDoc != value)
                {
                    _notSaveDoc = value;
                    OnPropertyChanged(nameof(NotSaveDoc));
                    OnPropertyChanged(nameof(IsShowNotSaveDoc));
                }
            }
        }

        /// <summary>
        /// Показувати бульбашку тільки для кнопок переходу на сторінки (не груп) і коли є дані, відмінні від "0"
        /// </summary>
        public bool IsShowNotSaveDoc =>
            KindDoc != eKindDoc.NotDefined &&
            !string.IsNullOrWhiteSpace(NotSaveDoc) &&
            NotSaveDoc.Trim() != "0";

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
