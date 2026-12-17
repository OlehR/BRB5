using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using Model;

namespace BRB5.Model
{
    public class Config
    {
        public static Action<string> BarCode;
        public static Action<double> OnProgress;
        public static string Manufacturer = "";
        public static string Model = "";
        public static int CodeWarehouse;
        public static string NameCompany = "?";
        static string _PathBRB;
        public static string PathBRB {get{ return string.IsNullOrEmpty(_PathBRB) ? $"https://dct.spar.uz.ua/apk/{(IsTest?"test/":"")}" : _PathBRB;} set { _PathBRB = value; } }
        public static string PathAPK => $"{PathBRB}ua.UniCS.TM.BRB6.apk";  //"https://media.githubusercontent.com/media/OlehR/BRB5/refs/heads/master/Apk/ua.UniCS.TM.BRB6.apk";
        public static string PathVer => $"{PathBRB}Ver.txt"; 
        public static List<int> CodesWarehouses { get; set; }
        //static eCompany _Company = eCompany.NotDefined;
        public static eTypeScaner TypeScaner;
        public static bool IsVisScan { get { return Config.TypeScaner == eTypeScaner.Camera || Config.TypeScaner == eTypeScaner.iOS; } }
        public static bool IsSoftKeyboard { get { return TypeScaner == eTypeScaner.Camera || TypeScaner == eTypeScaner.iOS || TypeScaner == eTypeScaner.ZebraWithOutKeyBoard || TypeScaner == eTypeScaner.NLS_MT93 || TypeScaner == eTypeScaner.ChainwayC66 || TypeScaner == eTypeScaner.ChainwayMC95 || TypeScaner == eTypeScaner.MEFERI_ME61 || TypeScaner == eTypeScaner.PM84; } }
        public static bool IsCreateBroadcastReceiver { get { return Config.TypeScaner != eTypeScaner.PM550 && Config.TypeScaner != eTypeScaner.ChainwayC61 && Config.TypeScaner != eTypeScaner.BitaHC61 && !IsVisScan ; /*Config.TypeScaner == eTypeScaner.NLS_MT93 && Config.TypeScaner == eTypeScaner.NLS_MT67 || Config.TypeScaner == eTypeScaner.PM351 || Config.TypeScaner == eTypeScaner.PM68 || Config.TypeScaner == eTypeScaner.PM84 || Config.TypeScaner == eTypeScaner.Zebra || Config.TypeScaner == eTypeScaner.ZebraWithOutKeyBoard || Config.TypeScaner == eTypeScaner.MetapaceM_K4 || Config.TypeScaner == eTypeScaner.ChainwayC61 || Config.TypeScaner == eTypeScaner.ChainwayC66 || Config.TypeScaner == eTypeScaner.BitaHC61 || Config.TypeScaner == eTypeScaner.NLS_MT93; */ } }
        public static bool IsShowNavigationBar { get { return Config.TypeScaner == eTypeScaner.iOS || Config.TypeScaner == eTypeScaner.BitaHC61 || Config.TypeScaner == eTypeScaner.ChainwayC61 || Config.TypeScaner == eTypeScaner.ChainwayC66 || Config.TypeScaner == eTypeScaner.ChainwayMC95 || Config.TypeScaner == eTypeScaner.Zebra || Config.TypeScaner == eTypeScaner.PM550 || Config.TypeScaner == eTypeScaner.PM351 || Config.TypeScaner == eTypeScaner.PM84 || Config.TypeScaner == eTypeScaner.PM68 || Config.TypeScaner == eTypeScaner.MetapaceM_K4; } }
        public static eCompany Company { get; set; } = eCompany.NotDefined;
        public static eCompany LocalCompany { get; set; } = eCompany.NotDefined; 
        public static eCompany CurrentIcon { get; set; } = eCompany.NotDefined;

        public static string PathDownloads = null;

        public static string ApiUrl1 { get; set; }

        public static string ApiUrl2 { get; set; }

        public static string ApiUrl3 { get; set; }
        public static string ApiUrl4 { get; set; }

        public static string SN;
        public static string Version;
        public static string OSVersion;
        public static string DeviceName;
        public static string ComPortScaner { get; set; } 
        public static DateTime DateLastLoadGuid { get; set; }
        public static int Ver { get; set; }
        public static bool IsViewAllWH { get; set; } = false;
        public static bool IsAutoLogin { get; set; } = false;
        public static bool IsVibration { get; set; } = false;
        public static bool IsSound { get; set; } = false;
        public static bool IsTest { get; set; } = true;
        public static bool IsFilterSave { get; set; } = false;
        //public static bool IsFullScreenScan { get; set; } = false;

        public static bool IsLoginCO = true;
        public static eLoginServer LoginServer = eLoginServer.Bitrix;
        public static string Login { get; set; } = null;
        public static string Password { get; set; } = null;
        public static eRole Role = eRole.NotDefined;
        public static int CodeUser { get; set; } = 233;
        public static System.Guid UserGuid { get; set; } = System.Guid.Empty;
        public static string NameUser { get; set; }
        public static eTypeUsePrinter TypeUsePrinter { get; set; } = eTypeUsePrinter.NotDefined;
        
        public static int GetCodeUnitWeight { get; set; } //{ get { return LocalCompany == eCompany.Sim23 /*|| Company == eCompany.Sim23FTP*/ ? 166 : 7; } }

        public static int GetCodeUnitPiece { get; set; } //{ get { return LocalCompany == eCompany.Sim23 /*|| Company == eCompany.Sim23FTP */? 796 : 19; } }

        public static string PathFiles { get { string res=@"D:\temp";
                try {
                    res = Path.Combine(Config.PathDownloads,"BRBFiles"); 
                    if(!Directory.Exists(res))
                        Directory.CreateDirectory(res);
                } catch (Exception e)
                { 
                } return res; } }

        public static IEnumerable<TypeDoc> TypeDoc;
        public static TypeDoc GetDocSetting(int pTypeDoc) => TypeDoc.FirstOrDefault(x => x.CodeDoc == pTypeDoc);

        //static object Lock= new object();
        public static NativeBase NativeBase;
        public static ePhotoQuality PhotoQuality { get;set; }

        public static int Compress { get; set; } = 90;
        public static eShopTM CodeTM { get; set; }
        public static bool IsVisOrderF3 { get; set; }=false;
        public static bool IsUseArticle { get; set; } = true;
        public static bool IsVisF_Keys => LocalCompany != eCompany.Sim23;
    }
}
