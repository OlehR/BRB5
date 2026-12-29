using BL.Connector;
using BRB5;
using BRB5.Model;
using BRB5.Model.DB;
using Microsoft.VisualBasic;
using SQLite;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Utils;
public static class ProtoDB
{ 
    public static int ReplaceAll(this SQLiteConnection SQL, IEnumerable objects)
    {
        int c = 0;

        SQL.RunInTransaction(delegate
            {
                foreach (object @object in objects)
                {
                    c += SQL.InsertOrReplace(@object);
                }
            });        
        return c;
    }
}

namespace BL
{
    public class DB
    {
        public static DB Db = null;
        public static DB GetDB(string pPathDB = null)
        {
            if (!string.IsNullOrEmpty(pPathDB))
            { BaseDir = pPathDB; }
            if (!string.IsNullOrEmpty(BaseDir) && Db == null)
                Db = new DB();
            //if(Db == null)
                Debug.WriteLine($"Error {pPathDB} Db=={Db}");
            return Db;
        }

        SQLiteConnection db;
        const string NameDB = "BRB6.db";
        public static string BaseDir = null;

        const string SqlCreateDB = @"
CREATE TABLE Wares (
    CodeWares          INTEGER  NOT NULL,
    CodeGroup          INTEGER  NOT NULL,
    NameWares          TEXT     NOT NULL,
    Article            INTEGER,
    CodeBrand          INTEGER,
    ArticlWaresBrand  TEXT,
    CodeUnit           INTEGER  NOT NULL,
    Description         TEXT,
    Vat                 NUMBER   NOT NULL DEFAULT 20,
    VatOperation       TEXT     NOT NULL DEFAULT 1,
    NameWaresReceipt  TEXT,
    CodeWaresRelative INTEGER,
    DaysLeft        TEXT,
    Expiration NUMBER   NOT NULL DEFAULT 0,
    DateInsert         DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP);
CREATE UNIQUE INDEX WaresId ON Wares (CodeWares);

CREATE TABLE UnitDimension (
    CodeUnit   INTEGER NOT NULL,
    NameUnit   TEXT    NOT NULL,
    AbrUnit    TEXT    NOT NULL,
    Description TEXT);
CREATE UNIQUE INDEX UnitDIMENSIONId ON UnitDIMENSION (CodeUnit);

CREATE TABLE AdditionUnit (
    CodeWares   INTEGER NOT NULL,
    CodeUnit    INTEGER NOT NULL,
    Coefficient  NUMBER  NOT NULL,
    DefaultUnit INTEGER NOT NULL DEFAULT (0) );
CREATE UNIQUE INDEX AdditionUnitId ON AdditionUnit (CodeWares,CodeUnit);

CREATE TABLE BarCode (
    CodeWares INTEGER NOT NULL,
    CodeUnit  INTEGER NOT NULL,
    BarCode   TEXT    NOT NULL);
CREATE UNIQUE INDEX BarCodeId ON BarCode ( CodeWares, CodeUnit, BarCode);
CREATE UNIQUE INDEX BarCodeBC ON BarCode (BarCode);

CREATE TABLE User (
    CodeUser   INTEGER NOT NULL,
    NameUser   TEXT NOT NULL,
    BarCode    TEXT NOT NULL,
    TypeUser  INTEGER NOT NULL,
    Login       TEXT NOT NULL,
    PassWord    TEXT NOT NULL
);
CREATE UNIQUE INDEX UserId ON User (CodeUser);
CREATE UNIQUE INDEX UserLogin ON User (Login);

CREATE TABLE Config (
    NameVar    TEXT      NOT NULL,
    DATAVar    TEXT      NOT NULL,
    TYPEVar    TEXT      NOT NULL DEFAULT 'string',
    DESCRIPTION TEXT,
    UserCreate TIMESTAMP NOT NULL  DEFAULT CURRENT_TIMESTAMP);
CREATE UNIQUE INDEX ConfigId ON Config ( NameVar);

CREATE TABLE Doc (
    DateDoc           DATE      NOT NULL,
    TypeDoc           INTEGER   NOT NULL DEFAULT (0),
    NumberDoc         TEXT      NOT NULL,
    CodeWarehouse     INTEGER   NOT NULL DEFAULT (0),
    CodeReason        INTEGER   DEFAULT (0),
    IdTemplate        INTEGER   NOT NULL DEFAULT (0),
    ExtInfo           TEXT,
    NameUser          TEXT,
    BarCode           TEXT,
    Description       TEXT,
    State             INTEGER   DEFAULT (0),
    IsControl         INTEGER   DEFAULT (0),
    NumberDoc1C       TEXT,
    DateOutInvoice    DATE,
    NumberOutInvoice  TEXT,
    Color             INTEGER,
    DTStart           TIMESTAMP DEFAULT null,
    DTEnd             TIMESTAMP DEFAULT null,
    DTUpdate          TIMESTAMP DEFAULT null,
    DTInsert          TIMESTAMP DEFAULT (current_timestamp),
    CountWares        INTEGER   DEFAULT (0),
    IsWithoutAcceptance INTEGER   DEFAULT (0)
);
CREATE UNIQUE INDEX DocId ON DOC (TypeDoc,NumberDoc);

CREATE TABLE DocWares (
    TypeDoc     INTEGER         NOT NULL DEFAULT (0),
    NumberDoc   TEXT            NOT NULL,
    OrderDoc    INTEGER         NOT NULL DEFAULT (0),
    CodeWares   INTEGER         NOT NULL,
    Quantity    NUMBER  NOT NULL,   
    QuantityOld NUMBER ,   
    CodeReason  INTEGER NOT NULL DEFAULT (0),
    ExpirationDate TIMESTAMP,
    DTUpdate    TIMESTAMP DEFAULT (current_timestamp ),
    DTInsert    TIMESTAMP       DEFAULT (current_timestamp )
);
--CREATE INDEX DocWaresTNO ON DocWares (TypeDoc, NumberDoc, OrderDoc, CodeReason);
CREATE INDEX DocWaresTNW ON DocWares (TypeDoc, NumberDoc, CodeWares );
CREATE UNIQUE INDEX DocWaresTNT ON DocWares (TypeDoc, NumberDoc, OrderDoc );

CREATE TABLE DocWaresSample (
    TypeDoc     INTEGER         NOT NULL DEFAULT (0),
    NumberDoc   TEXT,
    OrderDoc    INTEGER         NOT NULL,
    CodeWares   INTEGER         NOT NULL,
    CodeReason  INTEGER NOT NULL DEFAULT (0),
    Quantity     NUMBER,
    QuantityMin NUMBER,
    QuantityMax NUMBER,
    Name         TEXT,
    BarCode      TEXT,
    ExpirationDate TIMESTAMP,
    Expiration NUMBER,
    ExtInfo           TEXT
);
CREATE INDEX DOCWaresSampleBC ON DocWaresSample (BarCode);
CREATE UNIQUE INDEX DOCWaresSampleTNC ON DocWaresSample (TypeDoc, NumberDoc, CodeWares);

CREATE TABLE LogPrice (
    BarCode                TEXT,
    Status                  INTEGER,
    DTInsert               TIMESTAMP DEFAULT (current_timestamp ),
    IsSend                 INTEGER   DEFAULT 0,
    ActionType             INTEGER,
    PackageNumber          INTEGER,
    CodeWares              INTEGER,
    Article                 INTEGER,
    LineNumber             INTEGER,
    NumberOfReplenishment NUMERIC,
    NumberOfMR NUMERIC,
    Quantity     NUMBER,
    Price        NUMBER,
    CodeReason INTEGER,
    ExpirationDate DATE

);

CREATE TABLE Reason (
    Level INTEGER  DEFAULT (0),
    TypeWarehouse INTEGER  NOT NULL DEFAULT (0),
    CodeReason INTEGER  NOT NULL,
    NameReason TEXT     NOT NULL,
    DateInsert DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP);
CREATE UNIQUE INDEX ReasonId ON Reason (Level,CodeReason);

CREATE TABLE Warehouse (
    Code       INTEGER  PRIMARY KEY NOT NULL,
    Number     TEXT,
    Name       TEXT,
    TypeWarehouse INTEGER DEFAULT (0),
    CodeParent INTEGER DEFAULT (0),
    Url        TEXT,
    Address    TEXT,
    InternalIP TEXT,
    ExternalIP TEXT,
    Location TEXT,
    CodeTM INTEGER DEFAULT (0) );
CREATE INDEX WarehouseId ON Warehouse (Code);

CREATE TABLE TypeWarehouse (
    Code       INTEGER  PRIMARY KEY NOT NULL,
    Name       TEXT,
    IsTrade INTEGER DEFAULT (0) );
CREATE INDEX TypeWarehouseId ON TypeWarehouse (Code);

CREATE TABLE GroupWares (
    CodeGroup INTEGER PRIMARY KEY NOT NULL,
    NameGroup TEXT,
    IsAlcohol INTEGER DEFAULT (0) 
);
CREATE INDEX GroupWaresId ON GroupWares (CodeGroup);



CREATE TABLE RaitingTemplate(
 IdTemplate    INTEGER  NOT NULL, 
 Text TEXT,
 IsActive  INTEGER  NOT NULL DEFAULT (0) 
);
CREATE UNIQUE INDEX RaitingTemplateId ON RaitingTemplate (IdTemplate);

CREATE TABLE RaitingTemplateItem(    
    IdTemplate INTEGER         NOT NULL DEFAULT (0),
    Id INTEGER  NOT NULL,
    Parent INTEGER  NOT NULL,
    Text TEXT,
    Explanation TEXT,
    RatingTemplate INTEGER         NOT NULL DEFAULT (0),
    ExtInfo           TEXT,
    OrderRS INTEGER,
    ValueRating         NUMBER   NOT NULL DEFAULT (0),
    DTInsert    TIMESTAMP  DEFAULT (current_timestamp),
    DTDelete    TIMESTAMP
);
CREATE UNIQUE INDEX RaitingTemplateItemId ON RaitingTemplateItem (IdTemplate,Id);

CREATE TABLE RaitingDocItem(
    TypeDoc     INTEGER         NOT NULL DEFAULT (0),
    NumberDoc   TEXT,
    Id           INTEGER  NOT NULL,   
    Rating       INTEGER NOT NULL DEFAULT (0),   
    QuantityPhoto INTEGER NOT NULL DEFAULT (0),
    Note TEXT,
    DTInsert    TIMESTAMP  DEFAULT (current_timestamp)
);
CREATE UNIQUE INDEX RaitingDocItemId ON RaitingDocItem (TypeDoc,NumberDoc,Id);

CREATE TABLE DocWaresExpirationSample ( 
    NumberDoc   TEXT,
    DocId      TEXT NOT NULL,    
    CodeWares   INTEGER         NOT NULL,
    Quantity     NUMBER DEFAULT (0), 
    QuantityInput  NUMBER DEFAULT (0), 
    ExpirationDate TIMESTAMP,
    Expiration NUMBER,
    DaysLeft TEXT,
    IsHide INTEGER NOT NULL DEFAULT (0),
    OrderDoc    INTEGER NOT NULL DEFAULT (0),
    DateDoc DATE
);
CREATE UNIQUE INDEX DocWaresExpirationSampleTNC ON DocWaresExpirationSample 
        (NumberDoc, DocId, CodeWares);

CREATE TABLE DocWaresExpiration(   
    DateDoc    DATE  NOT NULL,
    NumberDoc   TEXT,
    DocId      TEXT NOT NULL,   
    CodeWares   INTEGER         NOT NULL,    
    QuantityInput     NUMBER,  
    ExpirationDateInput TIMESTAMP,
    DTUpdate         TIMESTAMP DEFAULT (current_timestamp ),
    DTInsert         TIMESTAMP DEFAULT (current_timestamp )
);
CREATE UNIQUE INDEX DocWaresExpirationTNC ON DocWaresExpiration (DateDoc, NumberDoc, DocId, CodeWares);

CREATE TABLE SKU (
    CodeSKU          INTEGER  NOT NULL,
    CodeWares          INTEGER  NOT NULL,    
    CodeUnit           INTEGER  NOT NULL);
CREATE UNIQUE INDEX SKUId ON SKU (CodeSKU);
";
        readonly int Ver = 27;
        
        string SqlTo11 = @"CREATE TABLE SKU (
    CodeSKU          INTEGER  NOT NULL,
    CodeWares          INTEGER  NOT NULL,    
    CodeUnit           INTEGER  NOT NULL);
CREATE UNIQUE INDEX SKUId ON SKU (CodeSKU);";
        string SqlTo12 = "alter TABLE Doc add CountWares INTEGER DEFAULT(0)";
        string SqlTo13 = @"alter TABLE Warehouse  add  TypeWarehouse INTEGER DEFAULT (0);
alter TABLE Warehouse add CodeParent INTEGER DEFAULT (0);
CREATE TABLE TypeWarehouse (
    Code       INTEGER  PRIMARY KEY NOT NULL,
    Name       TEXT,
    IsTrade INTEGER DEFAULT (0) );
CREATE INDEX TypeWarehouseId ON TypeWarehouse (Code);";
        string SqlTo14 = @"alter TABLE DocWaresExpirationSample add QuantityInput NUMBER DEFAULT (0)";
        string SqlTo15 = @"alter TABLE Reason add TypeWarehouse INTEGER  NOT NULL DEFAULT (0)";
        string SqlTo16 = @"alter TABLE DocWaresExpirationSample add IsHide INTEGER NOT NULL DEFAULT (0)";
        string SqlTo18 = @"alter TABLE LogPrice add NumberOfMR NUMERIC";
        string SqlTo19 = @"alter TABLE DocWaresExpirationSample add DateDoc DATE";
        string SqlTo22 = @"alter TABLE DocWares  add  DTUpdate TIMESTAMP;
alter TABLE Doc  add  DTUpdate TIMESTAMP DEFAULT null;
alter TABLE DocWaresExpiration add DTUpdate         TIMESTAMP;
alter TABLE DocWaresExpiration add DTInsert         TIMESTAMP;";

        string SqlTo23 = @"alter TABLE LogPrice add Quantity     NUMBER;
    alter TABLE LogPrice add Price NUMBER;
    alter TABLE LogPrice add CodeReason INTEGER;
    alter TABLE LogPrice add ExpirationDate DATE;";

        string SqlTo24 = @"alter TABLE DocWaresSample add ExtInfo TEXT;";

        string SqlTo26 = @"alter TABLE RaitingTemplateItem add ExtInfo TEXT;";

        string SqlTo27 = @"alter TABLE Doc add IsWithoutAcceptance INTEGER DEFAULT (0);";

        public static string PathNameDB { get { return Path.Combine(BaseDir, NameDB); } }

        public DB(string pBaseDir) : this() { BaseDir = pBaseDir; }
        public DB()
        {
            FileLogger.WriteLogMessage($"PathNameDB=>{PathNameDB}");
            if (!File.Exists(PathNameDB))
                CreateDB();
            else
                OpenDB();

            if (GetVersion < 10)
                CreateDB();
            else
            {                
                if (GetVersion < 11)
                    SetSQL(SqlTo11, 11);
                if (GetVersion < 12)
                    SetSQL(SqlTo12, 12);
                if (GetVersion < 13)
                    SetSQL(SqlTo13, 13);
                if (GetVersion < 14)
                    SetSQL(SqlTo14, 14);
                if (GetVersion < 15)
                    SetSQL(SqlTo15, 15);
                if (GetVersion < 16)
                    SetSQL(SqlTo16, 16);
                if (GetVersion < 17)
                    SetSQL(SqlTo16, 17);
                if (GetVersion < 18)
                    SetSQL(SqlTo18, 18);
                if (GetVersion < 19)
                    SetSQL(SqlTo19, 19);
                if (GetVersion < 22)
                    SetSQL(SqlTo22, 22);
                if (GetVersion < 23)
                    SetSQL(SqlTo23, 23);
                if (GetVersion < 24)
                    SetSQL(SqlTo24, 24);
                if (GetVersion < 26)
                    SetSQL(SqlTo26, 26);
                if (GetVersion < 27)
                    SetSQL(SqlTo27, 27);

            }
        }

        public bool CreateDB()
        {
            string Sql = null;
            try
            {
                DeleteDB();
                if (!File.Exists(PathNameDB))
                {
                    db = null;
                    OpenDB();
                    SetSQL(SqlCreateDB, Ver);
                    return true;
                }
                else
                    return false;
            }
            catch (Exception ex)
            {
                FileLogger.WriteLogMessage(this, "DB.CreateDB", ex);
                return false;
            }
        }

        public void CloseDB()
        { 
        db?.Close();
        Task.Delay(100);
            db = null;
        }

        public bool DeleteDB()
        {
            try
            {
                if (File.Exists(PathNameDB))
                {
                    CloseDB();
                    File.Delete(PathNameDB);                    
                    return true;
                }
            }
            catch (Exception ex)
            {
                FileLogger.WriteLogMessage(this, "DB.DeleteDB", ex);
            }
            return false;
        }

        public bool OpenDB(string pJournalMode = "WAL")
        {
            try
            {
                if (db == null)
                {
                    db = new SQLiteConnection(PathNameDB, false);
                    db.Execute("PRAGMA synchronous = EXTRA;");
                    db.Execute($"PRAGMA journal_mode = {pJournalMode};");
                    db.Execute("PRAGMA wal_autocheckpoint = 5;");
                }
                return true;
            }
            catch (Exception ex)
            {
                FileLogger.WriteLogMessage(this, $"OpenDB {pJournalMode}", ex);
                return false;
            }
        }

        void SetSQL(string pSQL, int pVer)
        {
            bool IsOk=true;
            foreach (var el in pSQL.Split(';'))
            {
                string Sql = el.Replace("\r\n", " ").Trim();
                try
                {
                    if (Sql.Length > 4 && !Sql.StartsWith("--"))
                        db.Execute(Sql);
                }
                catch (Exception e)
                { FileLogger.WriteLogMessage(this, "SetSQL", e); }
            }
            SetVersion(pVer);
        }

        public bool SetConfig<T>(string pName, T pValue)
        {
            string Value = (typeof(T) == typeof(DateTime) ? ((DateTime)(object)pValue).ToString("yyyy-MM-dd HH:mm:ss") : pValue.ToString());
            string SqlReplaceConfig = "replace into CONFIG(NameVar, DataVar, TypeVar) values(?, ?, ?)";
            return db.Execute(SqlReplaceConfig, pName, pValue, pValue.GetType().ToString()) > 0;
        }

        public T GetConfig<T>(string pStr, T Res = default)
        {
            //T Res = default;
            string SqlConfig = "SELECT DataVar FROM CONFIG WHERE UPPER(NameVar) = UPPER(trim(?))";
            try
            {
                if (typeof(T).BaseType == typeof(Enum))
                {
                    var r = db.ExecuteScalar<string>(SqlConfig, pStr);
                    if (!string.IsNullOrEmpty(r))
                        Res = (T)Enum.Parse(typeof(T), r, true);
                }
                else
                {
                    Res = db.ExecuteScalar<T>(SqlConfig, pStr);
                }
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return Res;
        }

        public int GetVersion => db?.ExecuteScalar<int>("PRAGMA user_version") ?? 0;

        public bool SetVersion(int pVer) => db.Execute($"PRAGMA user_version={pVer}") > 0;
        public bool ExecSQL(string pSQL) => db.Execute(pSQL) > 0;
        public IEnumerable<DocWaresEx> GetDocWares(DocId pDocId, eTypeResult pTypeResult, eTypeOrder pTypeOrder, int pCodeReason = 0)
        {
            var DS = Config.GetDocSetting(pDocId.TypeDoc);
            string Sql = "";
            string OrderQuery = pTypeOrder == eTypeOrder.Name ? "15,5" : "14 desc,1";
            string Reason = pCodeReason > 0 ? $" and CodeReason={pCodeReason}" : "";
            string Color = " ,0 as Ord";
            if (DS.TypeColor == 1)
            {
                //Color = ", case when dws.codewares is null then 2 else 0 end as Ord\n";

                Color = @", case 
                            when (coalesce(dws.quantity, 0) - coalesce(dw1.quantityinput, 0)) > 0.010 then 3 
                            when (coalesce(dws.quantity, 0) - coalesce(dw1.quantityinput, 0)) < -0.010 then 1 
                            else 0 
                        end as Ord ";
            }
            else
            if (DS.TypeColor == 2)
            {
                Color = @", case when coalesce(dws.quantity,0) - coalesce(dw1.quantityinput,0) <-0.010 then 3 
                                when coalesce(dws.quantity,0) - coalesce(dw1.quantityinput,0) >0.010 then 2
                                when coalesce(dws.quantity,0) - coalesce(dw1.quantityinput,0)=0 and quantityreason>0 then 1
                           else 0 end as Ord ";
            }
            try
            {

                if (pTypeResult == eTypeResult.All)
                {
                    Sql = $@"select d.TypeDoc as TypeDoc, d.numberdoc as NumberDoc, dw1.orderdoc as OrderDoc, dw1.CODEWARES as CodeWares,coalesce(dws.name,w.NAMEWARES) as NameWares,
                         --coalesce(dws.quantity,0) as QuantityOrderStr,
                         coalesce(dws.quantity,0) as QuantityOrder,
                        coalesce(dw1.quantityinput,0) as InputQuantity, coalesce(dws.quantitymin,0) as QuantityMin, 
                        coalesce(dws.quantitymax,0) as QuantityMax ,coalesce(d.IsControl,0) as IsControl, coalesce(dw1.quantityold,0) as QuantityOld
                      ,dw1.quantityreason as QuantityReason, Max(dw1.CodeReason,dws.CodeReason ) as CodeReason
                        {Color}
                        ,gw.NameGroup
                        ,w.codeunit as CodeUnit, dws.CodeReason as CodeReason
                        ,w.Article,dws.ExtInfo
                        ,1 as IsInputQuantityInDB
                        ,(select  BarCode from BarCode bc where bc.CodeWares=w.codewares limit 1) as BarCode
                            from Doc d  
                          join (select dw.typedoc ,dw.numberdoc, dw.codewares, sum(dw.quantity) as quantityinput,max(dw.orderdoc) as orderdoc,sum(quantityold) as quantityold,  sum(case when dw.CODEReason>0 then  dw.quantity else 0 end) as quantityreason,
                                       Max(CodeReason) as CodeReason  
                                        from docwares dw where 1=1 {Reason} group by dw.typedoc ,dw.numberdoc,codewares ) dw1 
                            on (dw1.numberdoc = d.numberdoc and d.typedoc=dw1.typedoc)
                          Left join Wares w on dw1.codewares = w.codewares 
                          Left join GroupWares gw on w.codeGroup=gw.CodeGroup
                          left join (
                            select  dws.typedoc ,dws.numberdoc, dws.codewares,dws.name, sum(dws.quantity) as quantity,  min(dws.quantitymin) as quantitymin, max(dws.quantitymax) as quantitymax, max(dws.CodeReason) as CodeReason, max(dws.ExtInfo) as ExtInfo
                                    from   DocWaresSample dws   group by dws.typedoc ,dws.numberdoc,dws.codewares,dws.name
                            ) as dws on d.numberdoc = dws.numberdoc and d.typedoc=dws.typedoc and dws.codewares = dw1.codewares
                          where d.typedoc={pDocId.TypeDoc} and  d.numberdoc = '{pDocId.NumberDoc}'
                       union all
                       select d.TypeDoc as TypeDoc, d.numberdoc as NumberDoc, dws.orderdoc+100000, dws.CODEWARES,coalesce(dws.name,w.NAMEWARES) as NAMEWARES,coalesce(dws.quantity,0) as quantityorder,coalesce(dw1.quantityinput,0) as quantityinput, coalesce(dws.quantitymin,0) as quantitymin, coalesce(dws.quantitymax,0) as quantitymax ,coalesce(d.IsControl,0) as IsControl, coalesce(dw1.quantityold,0) as quantityold
                           ,0 as  quantityreason, Max(dw1.CodeReason,dws.CodeReason ) as CodeReason
                      , 3 as Ord
                      ,gw.NameGroup
                      ,w.codeunit, dws.CodeReason
                      ,w.Article, dws.ExtInfo
                            ,case when dw1.quantityinput=0>0 then 1 else 0 end  as IsInputQuantityInDB
                        ,(select  BarCode from BarCode bc where bc.CodeWares=w.codewares limit 1) as BarCode
                          from Doc d  
                          join DocWaresSample dws on d.numberdoc = dws.numberdoc and d.typedoc=dws.typedoc --and dws.codewares = w.codewares
                          left join Wares w on dws.codewares = w.codewares 
                          Left join GroupWares gw on w.codeGroup=gw.CodeGroup
                          left join (select dw.typedoc ,dw.numberdoc, dw.codewares, sum(dw.quantity) as quantityinput,sum(dw.quantityold) as quantityold,
                                            Max(CodeReason) as CodeReason
                                        from DocWares dw where 1=1  {Reason} group by dw.typedoc ,dw.numberdoc,codewares) dw1 
                                 on (dw1.numberdoc = d.numberdoc and d.typedoc=dw1.typedoc and dw1.codewares = dws.codewares)
                          where dw1.TypeDoc is null and d.typedoc={pDocId.TypeDoc} and  d.numberdoc = '{pDocId.NumberDoc}'
                       order by {OrderQuery}";
                    var r = db.Query<DocWaresEx>(Sql);
                    return r;

                }
                if (pTypeResult == eTypeResult.OnlyInput)
                {
                    Sql = $@"select d.TypeDoc as TypeDoc, d.numberdoc as NumberDoc, dw1.orderdoc as OrderDoc, dw1.CODEWARES as CodeWares,coalesce(dws.name,w.NAMEWARES) as NameWares,
                        coalesce(dws.quantity,0) as QuantityOrderStr,
                        --coalesce(dw1.quantity,0) as InputQuantityStr,
                        coalesce(dw1.quantity,0) as InputQuantity,
                        coalesce(dws.quantitymin,0) as QuantityMin, coalesce(dws.quantitymax,0) as QuantityMax ,
                        coalesce(d.IsControl,0) as IsControl, coalesce(dw1.quantityold,0) as QuantityOld,dw1.CODEReason as  CodeReason
                        ,0 as Ord,w.codeunit
                        ,r.NameReason,w.Article, dws.ExtInfo
                        ,1 as IsInputQuantityInDB
                        ,(select  BarCode from BarCode bc where bc.CodeWares=w.codewares limit 1) as BarCode
                            from Doc d 
                            join DocWares dw1 on (dw1.numberdoc = d.numberdoc and d.typedoc=dw1.typedoc)
                            left join  Reason r on dw1.CodeReason=r.CodeReason and r.Level={-(int)DS.KindDoc}
                            left join Wares w on dw1.codewares = w.codewares 
                            left join (
                            select  dws.typedoc ,dws.numberdoc, dws.codewares,dws.name, sum(dws.quantity) as quantity,  min(dws.quantitymin) as quantitymin, max(dws.quantitymax) as quantitymax  , max(dws.ExtInfo) as ExtInfo
                                    from   DocWaresSample dws   group by dws.typedoc ,dws.numberdoc,dws.codewares,dws.name
                            ) as dws on d.numberdoc = dws.numberdoc and d.typedoc=dws.typedoc and dws.codewares = dw1.codewares
                            where d.typedoc={pDocId.TypeDoc} and  d.numberdoc = '{pDocId.NumberDoc}'
                         order by dw1.orderdoc desc";
                    var r = db.Query<DocWaresEx>(Sql);
                    return r;
                }
                /*if (pTypeResult == 3)
                {
                    Sql = $@"select d.TypeDoc as TypeDoc, d.numberdoc as NumberDoc, 
max(dw1.orderdoc) as OrderDoc, dw1.CODEWARES as CodeWares,
    coalesce(dws.name,w.NAMEWARES) as NameWares,
                        sum(coalesce(dws.quantity,0)) as QuantityOrderStr,
                        --coalesce(dw1.quantity,0) as InputQuantityStr,
                        sum(coalesce(dw1.quantity,0)) as InputQuantity,
                        sum(coalesce(dws.quantitymin,0)) as QuantityMin, 
                        sum(coalesce(dws.quantitymax,0)) as QuantityMax ,
                        sum(coalesce(d.IsControl,0)) as IsControl, 
                        sum(coalesce(dw1.quantityold,0)) as QuantityOld,
                        dw1.CODEReason as  CodeReason
                        ,0 as Ord,
                        w.codeunit as codeunit
                        ,(  select --dw.CodeReason,dw.quantity,r.NameReason--
group_concat(dw.CodeReason ||':' || dw.quantity ||':' ||r.NameReason ,';') 
from  DocWares dw 
    left join  Reason r on dw.CodeReason=r.CodeReason where dw1.numberdoc = dw.numberdoc and dw.typedoc=dw1.typedoc and dw.CodeWares=dw1.CodeWares ) as StrReason
,w.Article
                            from Doc d 
                            join DocWares dw1 on (dw1.numberdoc = d.numberdoc and d.typedoc=dw1.typedoc)
                            left join Wares w on dw1.codewares = w.codewares 
                            left join (
                            select  dws.typedoc ,dws.numberdoc, dws.codewares,dws.name, sum(dws.quantity) as quantity,  min(dws.quantitymin) as quantitymin, max(dws.quantitymax) as quantitymax  
                                    from   DocWaresSample dws   group by dws.typedoc ,dws.numberdoc,dws.codewares,dws.name
                            ) as dws on d.numberdoc = dws.numberdoc and d.typedoc=dws.typedoc and dws.codewares = dw1.codewares
                            where d.typedoc={pDocId.TypeDoc} and  d.numberdoc = '{pDocId.NumberDoc}'
                            group by d.TypeDoc, d.numberdoc,   dw1.CODEWARES ,coalesce(dws.name,w.NAMEWARES)
                         order by dw1.orderdoc desc";
                    var r = db.Query<DocWaresEx>(Sql);
                    return r;
                }*/

            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return null;
        }
        public bool DelDocWaresSend(DocId pDocId)
        {
            try
            {
                string Sql = @$"delete from DocWaresSample where TypeDoc={pDocId.TypeDoc} and NumberDoc='{pDocId.NumberDoc}'
and CodeWares in (select CodeWares from DocWares where TypeDoc={pDocId.TypeDoc} and NumberDoc='{pDocId.NumberDoc}')";
                db.Execute(Sql);
                Sql = @$"delete from DocWares where TypeDoc={pDocId.TypeDoc} and NumberDoc='{pDocId.NumberDoc}'";
                return db.Execute(Sql) > 0;
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return false;
        }

        public bool ReplaceDoc(IEnumerable<Doc> pDoc, int pTypeDoc = 0)
        {
            if (pDoc == null) return false;
            if (pTypeDoc != 0)
                db.Execute($"delete from Doc where TypeDoc={pTypeDoc} and (State=0 or  State is null)");

            if (!pDoc.Any()) return false;
            int c = 0;
            string Sql = $@"replace into Doc ( DateDoc, TypeDoc, NumberDoc, CodeWarehouse,
                                              CodeReason, 
                                              IdTemplate, ExtInfo, NameUser, BarCode, Description, 
                                              State,
                                              IsControl, NumberDoc1C, DateOutInvoice, NumberOutInvoice, Color,DTStart,DTEnd,CountWares,DTUpdate,IsWithoutAcceptance) values 
                                            (?,?,?,?,
                                             case when ?>0 then ? else (select max(d.CodeReason) from Doc d where d.Typedoc=? and d.numberdoc=? ) end,
                                             ?,?,?,?,?,
                                             case when ?>0 then ? else (select max(d.state) from Doc d where d.Typedoc=? and d.numberdoc=?) end,
                                             ?,?,?,?,?,
(select max(d.DTStart) from Doc d where d.Typedoc=? and d.numberdoc=? ),
(select max(d.DTEnd) from Doc d where d.Typedoc=? and d.numberdoc=? ),?,
(select max(d.DTUpdate) from Doc d where d.Typedoc=? and d.numberdoc=?),?
)";

            try
            {
                db.RunInTransaction(delegate
                {
                    foreach (Doc d in pDoc)
                    {
                        c += db.Execute(Sql, d.DateDoc, d.TypeDoc, d.NumberDoc, d.CodeWarehouse, d.CodeReason, d.CodeReason, d.TypeDoc, d.NumberDoc,
                                             d.IdTemplate, d.ExtInfo, d.NameUser, d.BarCode, d.Description,
                                             d.State, d.State, d.TypeDoc, d.NumberDoc,
                                             d.IsControl, d.NumberDoc1C, d.DateOutInvoice, d.NumberOutInvoice, d.Color + 7777,
                                             d.TypeDoc, d.NumberDoc, d.TypeDoc, d.NumberDoc, d.CountWares, d.TypeDoc, d.NumberDoc,d.IsWithoutAcceptance);
                    }
                });
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }            

            return c > 0;
        }


        public bool IsNeedSaveDoc(DocId pDocId, TypeDoc pTypeDoc)
        {
            var R = GetDoc(pTypeDoc, null, null, pDocId.NumberDoc);
            return R?.FirstOrDefault()?.IsNeedSave ?? false;
        }

        public IEnumerable<DocVM> GetDoc(TypeDoc pTypeDoc, string pBarCode = null, string pExFilrer = null,  string pNumberDoc = null, eSortDoc pSort = eSortDoc.DateDoc)
        {
            string OrderBy = pSort switch
            {
               eSortDoc.DateDoc => " order by d.DateDoc DESC",
               eSortDoc.NumberDoc => " order by d.NumberDoc DESC",
               eSortDoc.EditDoc => " order by max(dwu.DTUpdate, d.DTUpdate) DESC",
               _ => ""
            };
            string Sql = null ;
            try
            {
                 Sql = $@"select d.*, Wh.Address as Address,d.State as Color, case when dwu.DTUpdate>coalesce( d.DTUpdate, '0001-01-01')  then 1 else 0 end as IsNeedSave
, case when dwu.DTUpdate<coalesce( d.DTUpdate, '0001-01-01') || dwu.DTUpdate then 1 else 0 end as IsSaved
from Doc d 
 left join Warehouse  Wh on d.CodeWarehouse = wh.number 
 left join (select NumberDoc,max(DTUpdate) as DTUpdate from DocWares dw where TypeDoc = {pTypeDoc.CodeDoc} group by NumberDoc) dwu on  dwu.numberdoc=d.numberdoc
                                where TypeDoc = {pTypeDoc.CodeDoc} and DateDoc >= date(datetime(CURRENT_TIMESTAMP,'-{pTypeDoc.DayBefore} day'))" +
                                   (string.IsNullOrEmpty(pNumberDoc) ? "" : $" and d.NumberDoc like'%{pNumberDoc}%'") +
                                    (string.IsNullOrEmpty(pBarCode) ? "" : $" and BarCode like'%{pBarCode}%'") +
                                    (string.IsNullOrEmpty(pExFilrer) ? "" : $" and ExtInfo like'%{pExFilrer}%'") + @"
" + OrderBy;

                var res = db.Query<DocVM>(Sql);
                if (res.Count == 0 && !string.IsNullOrEmpty(pBarCode))
                {
                    Sql = $@"select d.*, Wh.Address as Address,d.State as Color, case when dwu.DTUpdate>coalesce( d.DTUpdate, '0001-01-01') then 1 else 0 end as IsNeedSave 
from Doc d 
 left join Warehouse  Wh on d.CodeWarehouse = wh.number 
 Join DOCWARESSAMPLE dw on dw.numberdoc=d.numberdoc and dw.TypeDoc=d.TypeDoc
 join barcode bc on dw.codewares=bc.CODEWARES
left join (select NumberDoc,max(DTUpdate) as DTUpdate from DocWares dw where TypeDoc = {pTypeDoc.CodeDoc} ) dwu on  dwu.numberdoc=d.numberdoc
   where d.TypeDoc = {pTypeDoc.CodeDoc} and DateDoc >= date(datetime(CURRENT_TIMESTAMP,'-{pTypeDoc.DayBefore} day'))
and bc.BarCode=?
" + OrderBy;
                    res = db.Query<DocVM>(Sql, pBarCode);
                }
                return res;
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name +"SQL=>" + Sql, e);
            }
            return [];
        }

        public string GetNotSaveDoc(TypeDoc pTypeDoc)
        {
            string Res= null;
            try
            {
                string Sql = pTypeDoc.KindDoc switch
                {
                    eKindDoc.PriceCheck => @"select  count(*) from LogPrice WHERE  Status<= 0 AND date(DTInsert) > date('now','-1 day')",
                    eKindDoc.Normal => $@"select count( case when dwu.DTUpdate>coalesce( d.DTUpdate, '0001-01-01')  then 1 else 0 end) 
from Doc d 
 left join Warehouse  Wh on d.CodeWarehouse = wh.number 
 left join (select NumberDoc,max(DTUpdate) as DTUpdate from DocWares dw where TypeDoc = {pTypeDoc.CodeDoc} group by NumberDoc) dwu on  dwu.numberdoc=d.numberdoc
                                where TypeDoc = {pTypeDoc.CodeDoc} and DateDoc >= date(datetime(CURRENT_TIMESTAMP,'-{pTypeDoc.DayBefore} day'))",
                                eKindDoc.ExpirationDate => "select count(*) from DocWaresExpiration where DATE(DateDoc) = DATE('now')",
                                _ => null
                };
                if(!string.IsNullOrEmpty(Sql))
                Res = db.ExecuteScalar<string>(Sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return Res;
        }

        public DocVM GetDoc(DocId pDocId)
        {
            try {
                string Sql = $@"select d.* , Wh.Name as Address from Doc d 
   left join Warehouse Wh on d.CodeWarehouse = wh.number 
   where d.TypeDoc = {pDocId.TypeDoc} and d.numberdoc = '{pDocId.NumberDoc}'";
                var r = db.Query<DocVM>(Sql);
                if (r != null && r.Count != 0)
                    return r.First();
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return null;
        }

        public ParseBarCode GetCodeWares(ParseBarCode pParseBarCode, bool pIsFirstRun = true)
        {
            try
            {
                string sql;
                if (pParseBarCode?.CodeWares > 0 && pParseBarCode?.BarCode?.Length == 13 && pParseBarCode?.Price > 0)
                {
                    sql = $"select count(*) from wares w where w.CodeWares={pParseBarCode.CodeWares}";
                    int n = db.ExecuteScalar<int>(sql);
                    if (n == 0)
                        pParseBarCode.CodeWares = 0;
                }

                if (pParseBarCode.SKU != 0 && pParseBarCode.CodeWares == 0)
                {
                    sql = @"select sku.CODEWARES,au.CodeUnit,au.Coefficient from SKU sku 
                                left join ADDITIONUNIT au on sku.CODEWARES=au.CODEWARES and au.DefaultUnit=1
                                where  sku.CodeSKU=?";
                    var rr = db.Query<AdditionUnit>(sql, pParseBarCode.SKU);
                    if (rr?.Count == 1)
                    {
                        var r = rr.FirstOrDefault();
                        if (r?.CodeWares > 0)
                        {
                            pParseBarCode.CodeWares = r.CodeWares;
                            pParseBarCode.Coefficient = r.Coefficient;
                            pParseBarCode.CodeUnit = r.CodeUnit;
                            return pParseBarCode;
                        }
                    }
                }

                sql = $@"select w.CODEWARES as CodeWares,w.NAMEWARES as NameWares,COALESCE(  au.COEFFICIENT,1) as Coefficient,bc.CODEUNIT as CodeUnit, ud.ABRUNIT as NameUnit,
                                 bc.BARCODE as BarCode ,w.CODEUNIT as BaseCodeUnit 
                                from BARCODE bc 
                                left join ADDITIONUNIT au on bc.CODEWARES=au.CODEWARES and au.CODEUNIT=bc.CODEUNIT
                                join wares w on w.CODEWARES=bc.CODEWARES 
                                join UNITDIMENSION ud on bc.CODEUNIT=ud.CODEUNIT 
                                where bc.BARCODE=?";

                var rr1 = db.Query<AdditionUnit>(sql, pParseBarCode.BarCode);
                if (rr1 != null && rr1.Count == 1)
                {
                    var r = rr1.FirstOrDefault();
                    if (r?.CodeWares > 0)
                    {
                        pParseBarCode.CodeWares = r.CodeWares;
                        pParseBarCode.Coefficient = r.Coefficient;
                        pParseBarCode.CodeUnit = r.CodeUnit;
                    }
                }
                else
                if (pParseBarCode.BarCode.Length == 13 && pParseBarCode.CodeWares == 0)
                {
                    sql = $@"select bc.codewares as CodeWares,bc.BARCODE as BarCode from BARCODE bc 
                                     join wares w on bc.codewares=w.codewares and w.codeunit={Config.GetCodeUnitWeight}
                                     where substr(bc.BARCODE,1,6)=?";
                    var rr = db.Query<DocWaresEx>(sql, pParseBarCode.BarCode[..6]);
                    foreach (var el in rr)
                    {
                        if (pParseBarCode.BarCode[..el.BarCode.Length].Equals(el.BarCode))
                        {
                            pParseBarCode.CodeWares = el.CodeWares;
                            pParseBarCode.Quantity = pParseBarCode.BarCode[8..12].ToDecimal() / 1000M;
                            break;
                        }
                    }
                }
                if (pParseBarCode.CodeWares == 0 && pIsFirstRun)
                {
                    try
                    {
                        BRB5.Model.Connector c = ConnectorBase.GetInstance();
                        AsyncHelper.RunSync(async () => await c.LoadGuidDataFromCodeAsync(new() { BarCode = [pParseBarCode.BarCode] }));
                        return GetCodeWares(pParseBarCode, false);
                    }
                    catch (Exception e)
                    {
                        FileLogger.WriteLogMessage(this, $"{System.Reflection.MethodBase.GetCurrentMethod().Name} LoadGuidDataFromCodeAsync", e);
                    }
                }
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, $"{System.Reflection.MethodBase.GetCurrentMethod().Name}", e);
            }
            return pParseBarCode;
        }
        public DocWaresEx GetScanData(DocId pDocId, ParseBarCode pParseBarCode)
        {
            DocWaresEx res = null;
            string sql;

            if (pParseBarCode == null)
                return null;
            try
            {
                bool IsSimpleDoc = false;
                if (pDocId.TypeDoc > 0)
                    IsSimpleDoc = Config.GetDocSetting(pDocId.TypeDoc).IsSimpleDoc;
                if (IsSimpleDoc)
                {
                    sql = $@"select dws.TypeDoc as TypeDoc, dws.NumberDoc as NumberDoc, dws.CODEWARES as CodeWares,dws.NAME as NameWares,1 as Coefficient,{Config.GetCodeUnitPiece} as CodeUnit, 'шт' as NameUnit ,
                             dws.BarCode as BarCode  ,{Config.GetCodeUnitPiece} as BaseCodeUnit  
                            from DocWaresSample dws
                         where  dws.Typedoc={pDocId.TypeDoc}  and dws.numberdoc=pDocId.NumberDoc and " +
                                (pParseBarCode.CodeWares > 0 ? $"dws.CODEWARES={pParseBarCode.CodeWares}" : $"dws.BarCode= {pParseBarCode.BarCode}");
                    var r = db.Query<DocWaresEx>(sql);
                    if (r != null && r.Count == 1)
                        res = r.First();
                }
                else
                {
                    if ((!string.IsNullOrEmpty(pParseBarCode.BarCode) && pParseBarCode.CodeWares == 0 && pParseBarCode.Article == 0) || pParseBarCode.Price > 0)
                        GetCodeWares(pParseBarCode);

                    /*if (pParseBarCode.CodeWares == 0 && pParseBarCode.SKU > 0)
                    {
                        sql = $@"select s.CodeWares from SKU s where s.CodeSKU={pParseBarCode.SKU}";
                        pParseBarCode.CodeWares = db.ExecuteScalar<long>(sql);
                    }*/

                    if (pParseBarCode.CodeWares > 0 || pParseBarCode.Article > 0 )
                    {
                        String Find = pParseBarCode.CodeWares > 0 ? $"w.CodeWares={pParseBarCode.CodeWares}" : $"w.ARTICLE={pParseBarCode.Article}";
                        sql = @"select w.CODEWARES,w.NAMEWARES as NameWares,COALESCE(au.COEFFICIENT,1.000) as Coefficient,w.CODEUNIT as CodeUnit, ud.ABRUNIT as NameUnit,
                            '' as BARCODE  ,w.CODEUNIT as BaseCodeUnit 
                                from WARES w 
                                left join ADDITIONUNIT au on w.CODEWARES=au.CODEWARES and au.CODEUNIT=w.CODEUNIT 
                                join UNITDIMENSION ud on w.CODEUNIT=ud.CODEUNIT 
                                where " + Find;
                        var r = db.Query<DocWaresEx>(sql);
                        if (r != null && r.Count == 1)
                            res = r.First();
                    }
                }
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            if (res != null && pDocId.NumberDoc != null)
            {
                res.ParseBarCode = pParseBarCode;
                //res.QuantityBarCode = pParseBarCode.Quantity;
                sql = $@"select coalesce(d.IsControl,0) as IsControl, coalesce(QuantityMax,0) as QuantityMax, coalesce(quantity,0) as QuantityOrder, 
       case when dws.Typedoc is not null or (select count() as IsRecord from DocWares dw where  d.Typedoc=dw.Typedoc and d.NumberDoc=dw.NumberDoc and dw.codewares={res.CodeWares} )>0  then 1 else 0 end as IsRecord 
      from Doc d
      left join DocWaresSample dws on d.Typedoc=dws.Typedoc and d.NumberDoc=dws.NumberDoc and dws.codewares={res.CodeWares}                         
      where  d.Typedoc={pDocId.TypeDoc} and d.NumberDoc='{pDocId.NumberDoc}'";
                var r = db.Query<DocWaresEx>(sql);
                if (r != null && r.Count == 1)
                {
                    var el = r.First();
                    res.QuantityMax = el.QuantityMax;
                    res.IsControl = el.IsControl;
                    res.QuantityOrder = el.QuantityOrder;
                    res.IsRecord = el.IsRecord;
                }
            }

            if (res != null)
            {
                res.NumberDoc = pDocId.NumberDoc;
                res.TypeDoc = pDocId.TypeDoc;
                res.ParseBarCode = pParseBarCode;
            }
            if (res != null && pParseBarCode.Coefficient > 1 && pParseBarCode.CodeUnit > 0)
            {
                res.Coefficient = pParseBarCode.Coefficient;
                res.CodeUnit = pParseBarCode.CodeUnit;
            }
            return res;
        }

        public IEnumerable<RaitingTemplateItem> GetRaitingTemplateItem(RaitingTemplate pRT)
        {
            string sql = @"select * from RaitingTemplateItem rti where IdTemplate=?
        order by case when rti.Id<0 then rti.Id else rti.Parent end,  case when rti.Id<0 then 0 else rti.Id end";
            return db.Query<RaitingTemplateItem>(sql, pRT.IdTemplate);
        }

        public IEnumerable<RaitingDocItem> GetRaitingDocItem(DocId pDoc)
        {
            string sql = $@"select d.TypeDoc,d.NumberDoc,Rs.Id, Rs.Parent as Parent, Rs.Text, Rs.Explanation, Rs.RatingTemplate, R.Rating, R.QuantityPhoto, R.Note,
                            Rs.OrderRS, Rs.DTDelete, Rs.ValueRating as ValueRating,R.DTInsert,Rs.ExtInfo
        from Doc d 
         join RaitingTemplateItem as Rs on (d.IdTemplate=RS.IdTemplate ) 
         left join RaitingDocItem R on (d.TypeDoc=R.TypeDoc and d.NumberDoc=R.NumberDoc and Rs.Id=R.id)
        where d.TypeDoc={pDoc.TypeDoc} and  d.NumberDoc='{pDoc.NumberDoc}'
        order by case when Rs.Id<0 then Rs.Id else Rs.Parent end ,  case when Rs.Id<0 then 0 else Rs.Id end";
            return db.Query<RaitingDocItem>(sql);
        }

        public bool ReplaceRaitingDocItem(RaitingDocItem pR)
        {
            FileLogger.WriteLogMessage(this, "ReplaceRaitingDocItem", $"RaitingDocItem=>{pR.ToJSON()}");
            //string Sql = @"replace into RaitingDocItem ( TypeDoc, NumberDoc, Id, Rating, QuantityPhoto, Note) values (?, ?, ?, ?, ?, ?)";
            //var res = db.Execute(Sql, pR.TypeDoc, pR.NumberDoc, pR.Id, pR.Rating, pR.QuantityPhoto, pR.Note) >= 0;
            string Sql = @"replace into RaitingDocItem (TypeDoc, NumberDoc, Id, Rating, QuantityPhoto, Note, DTInsert) values (?, ?, ?, ?, ?, ?, ?)";
            DateTime dt = pR.IsTimed
                ? (pR.Rating == 1 ? pR.DTInsert : default)  : DateTime.Now;  
            var res = db.Execute(Sql, pR.TypeDoc, pR.NumberDoc, pR.Id, pR.Rating, pR.QuantityPhoto, pR.Note, dt) >= 0;
            UpdateDocDTStartDTEnd(pR);
            return res;
        }

        void UpdateDocDTStartDTEnd(DocId pDoc)
        {
            string Sql = $@"update doc set  DTStart = case when DTStart is null then (DATETIME('NOW', 'LOCALTIME')) else DTStart end,
        DTEnd = (DATETIME('NOW', 'LOCALTIME')) where  Typedoc={pDoc.TypeDoc} and numberdoc={pDoc.NumberDoc}";
            try
            {
                db.Execute(Sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }

        }


        public bool ReplaceRaitingTemplateItem(IEnumerable<RaitingTemplateItem> pR)
        {
            //string Sql = @"replace into RaitingTemplateItem (  IdTemplate, Id, Parent, Text, RatingTemplate, OrderRS,DTDelete ) values 
            //                                         (@IdTemplate,@Id,@Parent,@Text,@RatingTemplate,@OrderRS,@DTDelete)";                                                   
            foreach (var el in pR) el.Explanation ??= el.Text; //!!!TMP Поки не буде приходитиз сервера

            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceRaitingTemplate(IEnumerable<RaitingTemplate> pR)
        {
            //string Sql = @"replace into RaitingTemplate ( IdTemplate, Text, IsActive ) values (@IdTemplate,@Text,@IsActive)";
            return db.ReplaceAll(pR) >= 0;
        }
        /*public int GetIdRaitingTemplate()
        {
            string Sql = @"select coalesce(max(IdTemplate),0)+1 from RaitingTemplate ";
            return db.ExecuteScalar<int>(Sql);
        }*/

        public int GetIdRaitingTemplateItem(RaitingTemplate pD)
        {
            string Sql = $@"select coalesce(max(Id),0)+1 from RaitingTemplateItem rs where rs.IdTemplate={pD.IdTemplate}";
            return db.ExecuteScalar<int>(Sql);
        }
        public IEnumerable<RaitingTemplate> GetRaitingTemplate()
        {
            string Sql = @"select * from RaitingTemplate";
            return db.Query<RaitingTemplate>(Sql);
        }

        public bool ReplaceDocWaresSample(IEnumerable<DocWaresSample> pDWS, bool IsReload = false)
        {
            int rr = pDWS.Where(r => r.CodeReason > 0).Count();
            rr++;
            // string Sql = @"replace into DocWaresSample ( TypeDoc, NumberDoc, OrderDoc, CodeWares, Quantity, QuantityMin, QuantityMax, Name, BarCode, ExpirationDate, Expiration) values 
            //                                           (@TypeDoc,@NumberDoc,@OrderDoc,@CodeWares,@Quantity,@QuantityMin,@QuantityMax,@Name,@BarCode,@ExpirationDate,@Expiration)";
            bool Res= db.ReplaceAll(pDWS) >= 0;
            if(IsReload)
                ReloadWares();
            return Res;
        }
        class R { public long CodeWares { get; set; } };
        void ReloadWares()
        {
           Task.Run(async () => {               
                string Sql = @"select distinct dws.codeWares from DocWaresSample dws
 left join Wares w on w.CodeWares=dws.CodeWares
 where w.CodeWares is null and dws.codeWares>0
 union 
 select distinct dw.codeWares from DocWares dw
 left join Wares w on w.CodeWares=dw.CodeWares
 where w.CodeWares is null and dw.CodeWares>0";
               GetGuid Par = new(){ CodeWares = db.Query<R>(Sql).Select(r => r.CodeWares) };
               if (Par.CodeWares?.Any()==true)
                {
                    BRB5.Model.Connector c = ConnectorBase.GetInstance();
                    await c.LoadGuidDataFromCodeAsync(Par);
                }
            });
        }

        public DocWaresSample GetDocWaresSample(DocWaresId pDW)
        {
            var r = db.Query<DocWaresSample>($"select * from DocWaresSample as dw  where dw.TypeDoc={pDW.TypeDoc}  and dw.NumberDoc= '{pDW.NumberDoc}' and dw.CodeWares={pDW.CodeWares}");
            return r.FirstOrDefault();
        }

        public bool ReplaceDocWares(DocWares pDW, bool pIsDelete = false)
        {
            FileLogger.WriteLogMessage(this, "ReplaceDocWares", $"DocWares=>{pDW?.ToJson()}");
            try
            {
                if (pIsDelete)
                    db.Execute($"delete from DocWares where TypeDoc={pDW.TypeDoc} and NumberDoc='{pDW.NumberDoc}' and CodeWares={pDW.CodeWares}");
                if (pDW.Quantity < 0)
                    return true;
                if (pDW.OrderDoc == 0)
                    pDW.OrderDoc = db.ExecuteScalar<int>($"select coalesce(max(OrderDoc),0)+1 from DocWares where TypeDoc={pDW.TypeDoc} and NumberDoc='{pDW.NumberDoc}'");

                string Sql = $@"replace into DocWares ( TypeDoc, NumberDoc, OrderDoc, CodeWares, Quantity, QuantityOld, CodeReason,ExpirationDate,DtUpdate) values 
                                                 ({pDW.TypeDoc},'{pDW.NumberDoc}',{pDW.OrderDoc},{pDW.CodeWares},{pDW.Quantity},{pDW.QuantityOld},{pDW.CodeReason},'{pDW.ExpirationDate}',DATETIME('NOW', 'LOCALTIME'))";

                return db.Execute(Sql) >= 0;
            }
            catch (Exception e)
            { FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e); return false; }
        }

        public IEnumerable<Warehouse> GetWarehouse()
        {
            string Sql = "select * from Warehouse";
            //db.ExecuteScalar<int>("select count(*) from Warehouse");
            return db.Query<Warehouse>(Sql);
        }

        public bool SetStateDoc(Doc pDoc)
        {
            try
            {
                string Sql = $@"Update Doc set State={pDoc.State}, DTUpdate = DATETIME('NOW', 'LOCALTIME') where TypeDoc = {pDoc.TypeDoc} and NumberDoc = '{pDoc.NumberDoc}'";
                return db.Execute(Sql) >= 0;
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
                return false;
            }
        }

        public bool ReplaceWarehouse(IEnumerable<Warehouse> pWh, bool pIsFull = false)
        {
            if (pIsFull) db.Execute("delete from warehouse");
            //string Sql = @"replace into Warehouse ( Code, Number, Name, Url, InternalIP, ExternalIP, Location ) values 
            //                                      (@CodeWarehouse,@Number,@Name,@Url,@InternalIP,@ExternalIP,@Location )";
            return db.ReplaceAll(pWh) >= 0;
        }

        public bool ReplaceTypeWarehouse(IEnumerable<TypeWarehouse> pTWh, bool pIsFull = false)
        {
            if (pIsFull) db.Execute("delete from TypeWarehouse");
            return db.ReplaceAll(pTWh) >= 0;
        }

        public bool ReplaceUser(IEnumerable<User> pUser)
        {
            //string Sql = @"replace into User ( CodeUser, NameUser, BarCode, Login, PassWord, TypeUser) values 
            //                                 (@CodeUser,@NameUser,@BarCode,@Login,@PassWord,@TypeUser)";
            return db.ReplaceAll(pUser) >= 0;
        }

        public User GetUserLogin(User pUser)
        {
            string sql = $@"select CodeUser, NameUser, BarCode, Login, PassWord, TypeUser from User where Login={pUser.Login} and PassWord={pUser.PassWord}";
            return db.Query<User>(sql)?.First();
        }

        public void InsLogPrice(LogPrice pLP)
        {
            string Sql = $@"insert into LogPrice ( BarCode, Status,  ActionType, PackageNumber, CodeWares, LineNumber, Article, NumberOfReplenishment, NumberOfMR) 
                                          values ('{pLP.BarCode}',{pLP.Status}, {pLP.ActionType},{pLP.PackageNumber},{pLP.CodeWares},{pLP.LineNumber},{(string.IsNullOrEmpty(pLP.Article) ? "0" : pLP.Article)},{pLP.NumberOfReplenishment},{pLP.NumberOfMR})";
            db.Execute(Sql);
            /* try
             {
                 db.Insert( pLP);
             }
             catch (Exception e)
             {
                 // Utils.WriteLog("e", TAG, "InsLogPrice >>" + e.toString());
             }*/
        }

        /// <summary>
        /// Пповнення стелажу СКЮ
        /// </summary>
        /// <param name="pLineNumber"></param>
        /// <param name="pNumberOfReplenishment"></param>
        public void UpdateReplenishment(int pLineNumber, decimal pNumberOfReplenishment)
        {
            try
            {
                string Sql = $"Update LogPrice set NumberOfReplenishment={pNumberOfReplenishment} where date('now', '-1 day') < DTInsert and  IsSend = 0 and LineNumber ={pLineNumber}"; //
                db.Execute(Sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
        }
        public void UpdateMR(int pLineNumber, decimal pNumberOfMR)
        {
            try
            {
                string Sql = $"Update LogPrice set NumberOfMR={pNumberOfMR} where date('now', '-1 day') < DTInsert and  IsSend = 0 and LineNumber ={pLineNumber}"; //
                db.Execute(Sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
        }

        public IEnumerable<LogPrice> GetSendData(int pLimit)
        {
            int varN;
            try
            {
                string sql = "select count(*) from LogPrice where IsSend=-1";
                varN = db.ExecuteScalar<int>(sql);

                if (varN < pLimit)
                {
                    sql = $"Update LogPrice set IsSend=-1 where rowid  IN (SELECT rowid FROM LogPrice WHERE IsSend=0 LIMIT {pLimit - varN})";
                    db.Execute(sql);
                }
                sql = "select * from LogPrice where IsSend=-1";
                return db.Query<LogPrice>(sql);
            }
            catch (Exception e) { FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e); }
            return null;
        }

        public IEnumerable<long> GetPrintPackageCodeWares(int pActionType, int pPackageNumber, bool pIsMultyLabel)
        {
            string ActionType = "";
            if (pActionType == 0)
                ActionType = " AND ActionType NOT IN (1,2)";
            else
                if (pActionType == 1)
                ActionType = " AND ActionType IN (1,2)";

            string Sql = $"SELECT {(pIsMultyLabel ? "" : "DISTINCT")} CodeWares FROM LogPrice WHERE CodeWares>0 and PackageNumber = {pPackageNumber} AND (Status <= 0 or Status=101  ) and date(DTInsert) > date('now','-1 day') {ActionType}";

            var n = db.Query<WaresPrice>(Sql);
            return n.Select(el => el.CodeWares);
        }

        public void AfterSendData()
        {
            db.Execute("Update LogPrice set IsSend=1 where IsSend=-1");
        }

        public InitDataPriceCheck GetCountScanCode()
        {
            try
            {
                string sql = @"select sum(case when IsSend=0 then 1 else 0 end) as AllScan,
                                      sum(case when Status=0 and IsSend=0 then 1 else 0 end) BadScan, 
                                      max(case when date(DTInsert) > date('now','-1 day') then PackageNumber else 0 end) as PackageNumber,
                                      max(case when date(DTInsert) > date('now','-1 day') then LineNumber else 0 end) as LineNumber
                                from LogPrice";
                var res = db.Query<InitDataPriceCheck>(sql);
                //return res;
                if (res != null && res.Count > 0)
                    return res.First();
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return null;
        }

        public IEnumerable<PrintBlockItems> GetPrintBlockItemsCount()
        {
            string Sql = @"select PackageNumber,count(DISTINCT case when ActionType in (1,2) then null else CodeWares end) as Normal,
                                  count(DISTINCT case when ActionType in (1,2) then CodeWares end) as Yellow 
                    from LogPrice WHERE  Status>= 0 AND date(DTInsert) > date('now','-1 day') 
                    GROUP BY PackageNumber";
            return db.Query<PrintBlockItems>(Sql);
        }


        public bool ReplaceDocWaresExpirationSample(IEnumerable<DocWaresExpirationSample> pDWS)
        {
            db.Execute("delete from DocWaresExpirationSample");
            //string Sql = @"replace into DocWaresExpirationSample ( NumberDoc, DocId, CodeWares, Quantity, ExpirationDate, Expiration, DaysLeft) values 
            //                                                     (@NumberDoc,@DocId,@CodeWares,@Quantity,@ExpirationDate,@Expiration,@DaysLeft)";
            return db.ReplaceAll(pDWS) >= 0;
        }

        public bool ReplaceDocWaresExpiration(DocWaresExpiration pDWS)
        {
            pDWS.DTUpdate = DateTime.Now;
            return db.InsertOrReplace(pDWS) >= 0;
        }

        public IEnumerable<DocExpiration> GetDocExpiration()
        {
            try
            {
                string sql = @"select gw.CodeGroup as NumberDoc,gw.NameGroup as Description,count(*) as Count,sum(d.CountInput) as CountInput from
(select DES.DocId,DES.CodeWares, case when de.DocId is  null and  des.QuantityInput=0 then 0 else 1 end as CountInput
 from DocWaresExpirationSample DES 
   left join DocWaresExpiration DE on DES.CodeWares=DE.CodeWares and DE.DocId=DES.DocId and DATE(DE.DateDoc) = DATE('now') 
    where DES.IsHide=0
                        union all 
        select  DE.DocId,DE.CodeWares,1 as nn
                                from DocWaresExpiration DE
                                left join DocWaresExpirationSample DES on DES.CodeWares=DE.CodeWares and DE.DocId=DES.DocId and DES.IsHide=0                                                              
                                where DATE(DE.DateDoc) = DATE('now') and DES.CodeWares is null
                                ) d
join Wares w on d.CodeWares=w.CodeWares
join GroupWares gw on w.codeGroup=gw.CodeGroup
group by gw.CodeGroup,gw.NameGroup
order by gw.NameGroup";
                return db.Query<DocExpiration>(sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return [];
        }

        public ExpirationDateElementVM GetScanDataExpiration(string pNumberDoc, ParseBarCode pParseBarCode)
        {
            ExpirationDateElementVM res = null;
            //Cursor mCur = null;
            string sql;

            if (pParseBarCode == null)
                return null;
            try
            {
                if (!string.IsNullOrEmpty(pParseBarCode.BarCode) && pParseBarCode.CodeWares == 0 && pParseBarCode.Article == 0)
                    GetCodeWares(pParseBarCode);

                // Пошук по коду
                if (pParseBarCode.CodeWares > 0 || pParseBarCode.Article > 0)
                {
                    String Find = pParseBarCode.CodeWares > 0 ? $"w.CodeWares={pParseBarCode.CodeWares}" : $"w.ARTICLE={pParseBarCode.Article}";
                    sql = $@"select  DES.NumberDoc,DES.DocId, w.CodeWares,w.NAMEWARES as NameWares, au.COEFFICIENT as Coefficient,w.CODEUNIT as CodeUnit, ud.ABRUNIT as NameUnit,
                            ( select group_concat(bc.BarCode,',') from BarCode bc where bc.CodeWares=w.CodeWares ) as BARCODE  ,w.CODEUNIT as BaseCodeUnit,
                            des.Quantity,des.Expiration,des.ExpirationDate, coalesce(des.DaysLeft, w.DaysLeft) DaysLeft, des.DateDoc
                                from WARES w 
                                join ADDITIONUNIT au on w.CODEWARES=au.CODEWARES and au.CODEUNIT=w.CODEUNIT 
                                join UNITDIMENSION ud on w.CODEUNIT=ud.CODEUNIT 
                                join DocWaresExpirationSample DES on w.CodeWares=DES.CodeWares
                                left join DocWaresExpiration DE on DES.CodeWares=DE.CodeWares and DE.DocId=DES.DocId and DATE(DE.DateDoc) = DATE('now')                              
                                where {Find}
                            order by case when DE.CodeWares is null then 1 else 0 end, des.IsHide,  des.ExpirationDate";
                    var r = db.Query<ExpirationDateElementVM>(sql);
                    if (r?.Count >= 1)
                    {
                        // @TypeDoc as TypeDoc, @NumberDoc as NumberDoc,
                        res = r.First();
                    }
                    if (res == null)
                    {
                        sql = $@"select  w.CodeGroup as NumberDoc,'zz'||hex(randomblob(15)) as DocId, w.CodeWares,w.NAMEWARES as NameWares, au.COEFFICIENT as Coefficient,w.CODEUNIT as CodeUnit, ud.ABRUNIT as NameUnit,
                            ( select group_concat(bc.BarCode,',') from BarCode bc where bc.CodeWares=w.CodeWares ) as BARCODE  ,w.CODEUNIT as BaseCodeUnit,
                            0 as Quantity, w.Expiration,--des.ExpirationDate,
                            w.DaysLeft, CURRENT_DATE DateDoc
                                from WARES w 
                                join ADDITIONUNIT au on w.CODEWARES=au.CODEWARES and au.CODEUNIT=w.CODEUNIT 
                                join UNITDIMENSION ud on w.CODEUNIT=ud.CODEUNIT                                                               
                                where " + Find;
                        r = db.Query<ExpirationDateElementVM>(sql);

                        if (r?.Count >= 1)
                        {
                            // @TypeDoc as TypeDoc, @NumberDoc as NumberDoc,
                            res = r.First();
                            res.ExpirationDate = new DateTime(DateTime.Now.Date.Year, DateTime.Now.Date.Month, 1);
                            if (pParseBarCode.Quantity > 0) res.Quantity = pParseBarCode.Quantity;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return res;
        }

        public IEnumerable<ExpirationDateElementVM> GetDataExpiration(string pNumberDoc, long pCodeWares = 0)
        {
            string sql = $@"select DES.OrderDoc, DES.NumberDoc,DES.DocId, w.CodeWares,w.NameWares as NameWares, au.Coefficient as Coefficient,w.CodeUnit as CodeUnit, ud.ABRUNIT as NameUnit,
                            ( select group_concat(bc.BarCode,',') from BarCode bc where bc.CodeWares=w.CodeWares ) as BARCODE  ,w.CodeUnit as BaseCodeUnit,
                            des.Quantity,des.Expiration,des.ExpirationDate,coalesce( des.DaysLeft, w.DaysLeft) as DaysLeft
,coalesce(DE.ExpirationDateInput,des.ExpirationDate) as ExpirationDateInput, coalesce(DE.QuantityInput,case when DES.QuantityInput>0 then DES.QuantityInput else null end) as QuantityInput,
des.DateDoc
                                from WARES w 
                                join ADDITIONUNIT au on w.CODEWARES=au.CODEWARES and au.CODEUNIT=w.CODEUNIT 
                                join UNITDIMENSION ud on w.CODEUNIT=ud.CODEUNIT 
                                join DocWaresExpirationSample DES on w.CodeWares=DES.CodeWares 
                                left join DocWaresExpiration DE on DES.CodeWares=DE.CodeWares and DE.DocId=DES.DocId and DATE(DE.DateDoc) = DATE('now')                             
                                where {(pCodeWares > 0 ? $"w.CodeWares={pCodeWares}" : "DES.IsHide=0 and w.CodeGroup = ? ")}                              
                        union all 
        select DES.OrderDoc, DE.NumberDoc,DE.DocId, w.CodeWares,w.NameWares as NameWares, au.Coefficient as Coefficient,w.CodeUnit as CodeUnit, ud.ABRUNIT as NameUnit,
                            ( select group_concat(bc.BarCode,',') from BarCode bc where bc.CodeWares=w.CodeWares ) as BARCODE  ,w.CodeUnit as BaseCodeUnit,
                            0 as Quantity,w.Expiration,des.ExpirationDate,w.DaysLeft,
DE.ExpirationDateInput, DE.QuantityInput, CURRENT_DATE DateDoc
                                from WARES w 
                                join ADDITIONUNIT au on w.CODEWARES=au.CODEWARES and au.CODEUNIT=w.CODEUNIT 
                                join UNITDIMENSION ud on w.CODEUNIT=ud.CODEUNIT 
                                join DocWaresExpiration DE on w.CodeWares=DE.CodeWares and DATE(DE.DateDoc) = DATE('now')
                                left join DocWaresExpirationSample DES on DES.CodeWares=DE.CodeWares and DE.DocId=DES.DocId  and DES.IsHide=0                                                            
                                where DES.CodeWares is null {(pCodeWares > 0 ? $"and w.CodeWares={pCodeWares}" : "and w.CodeGroup = ?")}
                                order by 1
";
            try
            {
                return db.Query<ExpirationDateElementVM>(sql, pNumberDoc, pNumberDoc);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return null;
        }


        public bool ReplaceWares(IEnumerable<Wares> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM Wares");
            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceAdditionUnit(IEnumerable<AdditionUnit> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM AdditionUnit");
            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceUnitDimension(IEnumerable<BRB5.Model.DB.UnitDimension> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM UnitDimension");
            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceBarCode(IEnumerable<BARCode> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM BarCode");
            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceReason(IEnumerable<BRB5.Model.DB.Reason> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM Reason");
            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceSKU(IEnumerable<BRB5.Model.DB.SKU> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM SKU");
            return db.ReplaceAll(pR) >= 0;
        }
        public bool ReplaceGroupWares(IEnumerable<GroupWares> pR, bool pIsFull = false)
        {
            if (pIsFull) ExecSQL("DELETE FROM GroupWares");
            return db.ReplaceAll(pR) >= 0;
        }

        public bool ReplaceExpirationWares(IEnumerable<ExpirationWares> pEW)
        {
            int c = 0;
            try
            {
                db.RunInTransaction(delegate { foreach (var el in pEW) c += db.Execute("Update Wares set DaysLeft=? where CodeWares=?", el.DaysLeft, el.CodeWares); });
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return c > 0;
        }

        public IEnumerable<DocWaresExpiration> GetDocWaresExpiration(string pNumberDoc=null)
        {
            string sql = "select * from DocWaresExpiration where DATE(DateDoc) = DATE('now') --and NumberDoc=?";
            return db.Query<DocWaresExpiration>(sql);//, pNumberDoc);
        }
        public IEnumerable<BRB5.Model.DB.Reason> GetReason(int pLevelReason, bool pIsWares = false)
        {
            string Sql = $"Select * FROM Reason where Level={(pIsWares ? -1 : 1) * pLevelReason}";
            return db.Query<BRB5.Model.DB.Reason>(Sql);
        }

        public IEnumerable<WaresAct> GetWaresAct(DocId Doc)
        {
            string sql = $@"select dw.CodeWares,sum(fact) as fact,sum(plan) as plan,w.NameWares, max(dw.CodeReason) as CodeReason, sum( case when dw.CodeReason>1 then fact else 0 end) as QuantityReason, w.Article
from 
    (SELECT dw.CodeWares, sum(dw.Quantity) as Fact,0 as plan ,case when dw.Quantity=0 then 0 else  dw.CodeReason end as CodeReason  from DocWares  dw 
        where dw.TypeDoc={Doc.TypeDoc} and dw.NumberDoc= '{Doc.NumberDoc}'
        group by dw.CodeWares,case when dw.Quantity=0 then 0 else  dw.CodeReason end
     union all
     SELECT dw.CodeWares, 0 as Fact,sum(dw.Quantity) as plan, dw.CodeReason as CodeReason from DocWaresSample  dw 
        where dw.TypeDoc={Doc.TypeDoc}  and dw.NumberDoc= '{Doc.NumberDoc}'
     group by dw.CodeWares,dw.CodeReason) dw
     join wares w on dw.CodeWares=w.CodeWares
group by dw.CodeWares, w.NameWares, w.Article
";
            try
            {
                return db.Query<WaresAct>(sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
            return null;
        }

        public bool SetDocReason(Doc Doc)
        {
            string Sql = $@"Update Doc set CodeReason={Doc.CodeReason}  where TypeDoc = {Doc.TypeDoc} and NumberDoc = '{Doc.NumberDoc}'";
            return db.Execute(Sql) >= 0;
        }
        public string Repair()
        {
            try
            {
                db.Execute("vacuum;");
                db.Execute("REINDEX;");
                return "Ok";
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
                return e.Message;
            }
        }

        public IEnumerable<Warehouse> GetWarehouseCreateDoc(int pCodeWarehouse)
        {
            string Sql = $@"select wh.Code,wh.Number,tw.name,wh.Url,wh.Address,wh.InternalIP,Wh.ExternalIP,Wh.Location,Wh.CodeTM,Wh.TypeWarehouse,Wh.CodeParent
 from Warehouse wh 
join Warehouse whd on wh.CodeParent=whd.CodeParent
join TypeWarehouse TW on TW.code=wh.TypeWarehouse -- and tw.code<>0 
where whd.Code={pCodeWarehouse}";
            return db.Query<Warehouse>(Sql);
        }

        public void ClearDoc()
        {
            db.Execute("DELETE FROM DOC");
            db.Execute("DELETE FROM DocWaresSample");
            db.Execute("DELETE FROM DocWares");
        }

        public bool DelDocData(DocId pD)
        {
            FileLogger.WriteLogMessage(this, "DelDocData", $"Data=>{pD.ToJSON()}");
            try
            {
                db.Execute($@"delete from DocWaresSample where TypeDoc={pD.TypeDoc} and NumberDoc='{pD.NumberDoc}'
                       and CodeWares in (select CodeWares from DocWares where TypeDoc={pD.TypeDoc} and NumberDoc='{pD.NumberDoc}' and Quantity>=0 )");
                return db.Execute($@"delete from DocWares where TypeDoc={pD.TypeDoc} and NumberDoc='{pD.NumberDoc}'") >= 0;
            }
            catch (Exception e)
            { FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e); return false; }
        }
        public void UpdatePromoProposalItem(int pLineNumber, decimal pQuantity, decimal pPrice, int pCodeReason, DateTime pExpirationDate)
        {
            try
            {
                string Sql = $"Update LogPrice set Quantity={pQuantity}, Price={pPrice}, CodeReason={pCodeReason}, ExpirationDate='{pExpirationDate.ToString("yyyy-MM-dd")}' where date('now', '-1 day') < DTInsert and  IsSend = 0 and LineNumber ={pLineNumber}"; //
                db.Execute(Sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
            }
        }
        public IEnumerable<DocWaresPromo> GetPromoProposalItems()
        {
            try
            {
                string Sql = @"
            SELECT 
                lp.LineNumber, 
                lp.CodeWares, 
                lp.Quantity, 
                lp.Price, 
                lp.CodeReason, 
                lp.ExpirationDate,
                w.NameWares AS WareName, 
                w.Article,
                coalesce(r.NameReason, cast((-lp.CodeReason) as text) || '%') AS Reason
            FROM LogPrice lp
            LEFT JOIN Wares w ON lp.CodeWares = w.CodeWares
            LEFT JOIN Reason r ON lp.CodeReason = r.CodeReason
            WHERE date('now', '-1 day') < lp.DTInsert 
              AND lp.IsSend = 0 
              AND lp.Quantity > 0";

                return db.Query<DocWaresPromo>(Sql);
            }
            catch (Exception e)
            {
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
                return Enumerable.Empty<DocWaresPromo>();
            }
        }
    }
}