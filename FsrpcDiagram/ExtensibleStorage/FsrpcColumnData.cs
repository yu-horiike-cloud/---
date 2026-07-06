using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;

namespace FsrpcDiagram.ExtensibleStorage
{
    class FsrpcColumnData : ExtensibleStorageBase
    {
        static readonly string SCHEMA_NAME = nameof(FsrpcColumnData);

        #region モデル変換情報
        static readonly string FIELDNAME_BASEINFO = "BaseInfo";
        static readonly string FIELDDESC_BASEINFO = "コンクリート下端を決定した要素の情報";

        static readonly string FIELDNAME_GIRDERINFO = "GirderInfo";
        static readonly string FIELDDESC_GIRDERINFO = "取り付く梁の情報";

        static readonly string FIELDNAME_DIAPHRAGMINFO = "DiaphragmInfo";
        static readonly string FIELDDESC_DIAPHRAGMINFO = "配置したダイヤフラム情報";
        #endregion モデル変換情報

        #region 先付部品情報
        static readonly string FIELDNAME_PLACEDINSERTINFO = "PlacedInsertInfo";
        static readonly string FIELDDESC_PLACEDINSERTINFO = "配置したインサート情報";

        static readonly string FIELDNAME_PLACEDCONDUCTORINFO = "PlacedConductorInfo";
        static readonly string FIELDDESC_PLACEDCONDUCTORINFO = "配置した避雷導体用電線情報";

		static readonly string FILEDNAME_CORNERGUARDINFO = "CornerGuardInnfo";
		static readonly string FILEDDESC_CORNERGUARDINFO = "コーナーガード情報";

		static readonly string FIELDNAME_LASTUPDATED = "LastUpdated";
        static readonly string FIELDDESC_LASTUPDATED = "先付部品編集の最終更新日時";
        #endregion 先付部品情報

        #region 鉄筋情報
        static readonly string FIELDNAME_REBARINFO = "RebarInfo";
        static readonly string FIELDDESC_REBARINFO = "鉄筋情報";
        #endregion 鉄筋情報

        static readonly string GUID_EXTENSIBLESTORAGE = "{3553D457-06AE-49D2-BD5D-2CCC92002662}";

        static FieldInfo[] _fieldStructs = new FieldInfo[]
        {
            new FieldInfo(){Name = FIELDNAME_BASEINFO, Desc = FIELDDESC_BASEINFO, Type=typeof(string)},
            new FieldInfo(){Name = FIELDNAME_GIRDERINFO, Desc = FIELDDESC_GIRDERINFO, Type=typeof(string)},
            new FieldInfo(){Name = FIELDNAME_DIAPHRAGMINFO, Desc = FIELDDESC_DIAPHRAGMINFO, Type=typeof(string)},
            new FieldInfo(){Name = FIELDNAME_PLACEDINSERTINFO, Desc = FIELDDESC_PLACEDINSERTINFO, Type=typeof(string)},
			new FieldInfo(){Name = FILEDNAME_CORNERGUARDINFO, Desc = FILEDDESC_CORNERGUARDINFO, Type=typeof(string) },
			new FieldInfo(){Name = FIELDNAME_PLACEDCONDUCTORINFO, Desc = FIELDDESC_PLACEDCONDUCTORINFO, Type=typeof(string)},
            new FieldInfo(){Name = FIELDNAME_LASTUPDATED, Desc = FIELDDESC_LASTUPDATED, Type=typeof(string)},
            new FieldInfo(){Name = FIELDNAME_REBARINFO, Desc = FIELDDESC_REBARINFO, Type=typeof(string) },
        };

        enum FIELD_TYPE
        {
            BASE,
            GIRDER,
            DIAPHRAGM,
            INSERT,
			CORNERGUARD,
			CONDUCTOR,
            LASTUPDATE,
            REBAR
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="addinId"></param>
        public FsrpcColumnData(Guid addinId) : base(addinId, new Guid(GUID_EXTENSIBLESTORAGE), SCHEMA_NAME, _fieldStructs)
        {
        }

        #region モデル変換情報
        public void SetColumnData(Document doc, Element column, ColumnConvertModel convertInfo)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    Entity entity = GetEntity(column);

                    SetBaseInfo(ref entity, convertInfo.BaseModel);

                    SetGirderInfo(ref entity, convertInfo.ColumnGirderConvertArray);

                    SetDiaphragmInfo(ref entity, convertInfo.DiaphragmModel);

                    column.SetEntity(entity);
                }
                t.Commit();
            }
        }

        void SetBaseInfo(ref Entity entity, ColumnBaseConvertModel baseInfo)
        {
            using (MemoryStream ms = new MemoryStream())
            using (StreamReader sr = new StreamReader(ms))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ColumnBaseConvertModel));
                serializer.WriteObject(ms, baseInfo);
                ms.Position = 0;

                entity.Set<string>(FieldList[(int)FIELD_TYPE.BASE], sr.ReadToEnd());
            }
        }

        void SetGirderInfo(ref Entity entity, List<ColumnGirderConvertModel> girderInfo)
        {
            using (MemoryStream ms = new MemoryStream())
            using (StreamReader sr = new StreamReader(ms))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<ColumnGirderConvertModel>));
                serializer.WriteObject(ms, girderInfo);
                ms.Position = 0;

                entity.Set<string>(FieldList[(int)FIELD_TYPE.GIRDER], sr.ReadToEnd());
            }
        }

        void SetDiaphragmInfo(ref Entity entity, ColumnDiaphragmConvertModel diaphragmInfo)
        {
            using (MemoryStream ms = new MemoryStream())
            using (StreamReader sr = new StreamReader(ms))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ColumnDiaphragmConvertModel));
                serializer.WriteObject(ms, diaphragmInfo);
                ms.Position = 0;

                entity.Set<string>(FieldList[(int)FIELD_TYPE.DIAPHRAGM], sr.ReadToEnd());
            }
        }

        public ColumnConvertModel GetColumnData(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;

                ColumnConvertModel data = new ColumnConvertModel();
                data.BaseModel = GetBaseInfo(entity);
                data.ColumnGirderConvertArray = GetGirderInfo(entity);
                data.DiaphragmModel = GetDiaphragmInfo(entity);

                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public string GetBaseInfo(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;
                ColumnBaseConvertModel baseModel = GetBaseInfo(entity);
                return string.Format("(種類={0},上端={1:N0},厚さ={2:N0},下端={3:N0},ID={4})"
                    , GetBaseEleType(baseModel.BaseElemType)
                    , UnitUtils.ConvertFromInternalUnits(baseModel.Offset, UnitTypeId.Millimeters)
                    , UnitUtils.ConvertFromInternalUnits(baseModel.Thickness, UnitTypeId.Millimeters)
                    , UnitUtils.ConvertFromInternalUnits(baseModel.BottomOffset, UnitTypeId.Millimeters)
                    , baseModel.BaseElementId);
            }
            catch (Exception)
            {
                return null;
            }
        }

        string GetBaseEleType(ColumnBaseConvertModel.BASEELEM_TYPE type)
        {
            switch (type)
            {
                case ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR:
                    return "床";

                case ColumnBaseConvertModel.BASEELEM_TYPE.FOUNDATIONGIRDER:
                    return "梁"; // 基礎梁

                case ColumnBaseConvertModel.BASEELEM_TYPE.DIAPHRAGM:
                    return "ダ"; // ダイヤフラム

                case ColumnBaseConvertModel.BASEELEM_TYPE.BOTTOMCOLUMN:
                    return "柱";   // 下層柱

                default:
                    return string.Empty;
            }

        }

        public string GetGirderInfo(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;
                List<ColumnGirderConvertModel> girders = GetGirderInfo(entity);
                List<string> tmp = new List<string>();
                foreach (ColumnGirderConvertModel girder in girders)
                {
                    tmp.Add(string.Format("(片持ち={0},上端={1:N0},梁せい={2:N0},下端={3:N0},ID={4})"
                        , girder.IsCantilever ? "〇" : "×"
                        , UnitUtils.ConvertFromInternalUnits(girder.Offset, UnitTypeId.Millimeters)
                        , UnitUtils.ConvertFromInternalUnits(girder.Height, UnitTypeId.Millimeters)
                        , UnitUtils.ConvertFromInternalUnits(girder.Bottom, UnitTypeId.Millimeters)
                        , girder.GirderId));
                }
                return string.Join("：", tmp);
            }
            catch (Exception)
            {
                return null;
            }
        }

        ColumnBaseConvertModel GetBaseInfo(Entity entity)
        {
            try
            {
                ColumnBaseConvertModel data = new ColumnBaseConvertModel();

                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.BASE]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ColumnBaseConvertModel));
                    data = serializer.ReadObject(ms) as ColumnBaseConvertModel;
                }

                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        List<ColumnGirderConvertModel> GetGirderInfo(Entity entity)
        {
            try
            {
                List<ColumnGirderConvertModel> data = new List<ColumnGirderConvertModel>();

                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.GIRDER]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<ColumnGirderConvertModel>));
                    data = serializer.ReadObject(ms) as List<ColumnGirderConvertModel>;
                }

                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        ColumnDiaphragmConvertModel GetDiaphragmInfo(Entity entity)
        {
            try
            {
                ColumnDiaphragmConvertModel data = new ColumnDiaphragmConvertModel();
                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.DIAPHRAGM]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ColumnDiaphragmConvertModel));
                    data = serializer.ReadObject(ms) as ColumnDiaphragmConvertModel;
                }

                return data;
            }
            catch (Exception)
            {
                return null;
            }

        }

        #endregion モデル変換情報

        #region 先付部品情報

        /// <summary>
        /// 配置済みインサート情報設定
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <param name="placedInsertDataList"></param>
        public void SetInsertData(Document doc, Element column, List<EditInsertViewModel> placedInsertDataList)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    Entity entity = GetEntity(column);
                    entity.Set<string>(FieldList[(int)FIELD_TYPE.LASTUPDATE], DateTimeUtilities.GetCurrentDateTime());

                    using (MemoryStream ms = new MemoryStream())
                    using (StreamReader sr = new StreamReader(ms))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<EditInsertViewModel>));
                        serializer.WriteObject(ms, placedInsertDataList);
                        ms.Position = 0;

                        entity.Set<string>(FieldList[(int)FIELD_TYPE.INSERT], sr.ReadToEnd());

                        column.SetEntity(entity);
                    }
                }
                t.Commit();
            }
        }

        /// <summary>
        /// 配置済みインサート情報取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <returns></returns>
        public List<EditInsertViewModel> GetInsertData(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;

                List<EditInsertViewModel> data = new List<EditInsertViewModel>();

                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.INSERT]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<EditInsertViewModel>));
                    data = serializer.ReadObject(ms) as List<EditInsertViewModel>;
                }

                return data;
            }
            catch (Exception e)
            {
                string err =e.Message;
                return null;
            }
        }

        /// <summary>
        /// 配置済み避雷導体用電線情報設定
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <param name="placedInsertDataList"></param>
        public void SetConductorData(Document doc, Element column, EditConductorViewModel placedConductorData)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    Entity entity = GetEntity(column);
                    entity.Set<string>(FieldList[(int)FIELD_TYPE.LASTUPDATE], DateTimeUtilities.GetCurrentDateTime());

                    using (MemoryStream ms = new MemoryStream())
                    using (StreamReader sr = new StreamReader(ms))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(EditConductorViewModel));
                        serializer.WriteObject(ms, placedConductorData);
                        ms.Position = 0;

                        entity.Set<string>(FieldList[(int)FIELD_TYPE.CONDUCTOR], sr.ReadToEnd());

                        column.SetEntity(entity);
                    }
                }
                t.Commit();
            }
        }

        /// <summary>
        /// 配置済み避雷導体用電線情報取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <returns></returns>
        public EditConductorViewModel GetConductorData(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;

                EditConductorViewModel data = new EditConductorViewModel();

                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.CONDUCTOR]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(EditConductorViewModel));
                    data = serializer.ReadObject(ms) as EditConductorViewModel;
                }

                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

		/// <summary>
		/// コーナーガード情報設定(下端からの高さ)
		/// 単位：mm
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="column"></param>
		/// <param name="bottomHeight"></param>
		public void SetCornerGuardData(Document doc, Element column, double bottomHeight)
		{
			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(column);
					entity.Set<string>(FieldList[(int)FIELD_TYPE.LASTUPDATE], DateTimeUtilities.GetCurrentDateTime());
					entity.Set<string>(FieldList[(int)FIELD_TYPE.CORNERGUARD], bottomHeight.ToString());
					column.SetEntity(entity);
					
				}
				t.Commit();
			}
		}

		/// <summary>
		/// コーナーガード情報取得(下端からの高さ)
		/// 単位：mm
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="column"></param>
		/// <returns></returns>
		public double GetCornerGuardData(Document doc, Element column)
		{
			try
			{
				Entity entity = GetEntity(column, false);
				if (entity == null || entity.Schema == null)
					return -1;

				EditConductorViewModel data = new EditConductorViewModel();

				string str = entity.Get<string>(FieldList[(int)FIELD_TYPE.CORNERGUARD]);
				if(double.TryParse(str, out double dVal))
				{
					return dVal;
				}
			}
			catch (Exception)
			{
				return -1;
			}
			return -1;
		}

        /// <summary>
        /// 最終更新日設定
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <param name="updated"></param>
        public void SetLastUpdated(Document doc, Element column)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    Entity entity = GetEntity(column);
                    entity.Set<string>(FieldList[(int)FIELD_TYPE.LASTUPDATE], DateTimeUtilities.GetCurrentDateTime());

                    column.SetEntity(entity);
                }
                t.Commit();
            }
        }

        /// <summary>
        /// 最終更新日取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <returns></returns>
        public string GetLastUpdated(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;


                return entity.Get<string>(FieldList[(int)FIELD_TYPE.LASTUPDATE]);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }


        #endregion 先付部品情報

        #region 鉄筋情報

        public void SetRebarInfo(Document doc, Element column, ColumnRebarModel rebarInfo)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
            {
                if (t.Start() == TransactionStatus.Started)
                    SetRebarInfoWithoutTrans(doc, column, rebarInfo);
                t.Commit();
            }
        }

        public void SetRebarInfoWithoutTrans(Document doc, Element column, ColumnRebarModel rebarInfo)
        {
            Entity entity = GetEntity(column);

            using (MemoryStream ms = new MemoryStream())
            using (StreamReader sr = new StreamReader(ms))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ColumnRebarModel));
                serializer.WriteObject(ms, rebarInfo);
                ms.Position = 0;

                entity.Set<string>(FieldList[(int)FIELD_TYPE.REBAR], sr.ReadToEnd());

                column.SetEntity(entity);
            }
        }

        public ColumnRebarModel GetRebarInfo(Document doc, Element column)
        {
            try
            {
                Entity entity = GetEntity(column, false);
                if (entity == null || entity.Schema == null)
                    return null;

                ColumnRebarModel data = new ColumnRebarModel();

                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.REBAR]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(ColumnRebarModel));
                    data = serializer.ReadObject(ms) as ColumnRebarModel;
                }

                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        #endregion 鉄筋情報
    }
}
