using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using FsrpcDiagram.UI.ViewModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;

namespace FsrpcDiagram.ExtensibleStorage
{
	class FsrpcConstructionData : ExtensibleStorageBase
	{
		static readonly string SCHEMA_NAME = nameof(FsrpcConstructionData);

		static readonly string FIELDNAME_COMMONSETTING = "CommonSetting";
		static readonly string FIELDDESC_COMMONSETTING = "プロジェクト単位で設定した情報";

		static readonly string FIELDNAME_MARKSETTING = "MarkSetting";
		static readonly string FIELDDESC_MARKSETTING = "符号単位で設定した情報";

		static readonly string FIELDNAME_ATTACHEDPARTSINFO = "AttachedPartsInfo";
		static readonly string FIELDDESC_ATTACHEDPARTSINFO = "先付部品情報";
		
		static readonly string GUID_EXTENSIBLESTORAGE = "{B3A7CCDF-9078-4CF1-B7C9-E0800C9A3B4D}";

		static FieldInfo[] _fieldStructs = new FieldInfo[]
		{
			new FieldInfo(){Name = FIELDNAME_COMMONSETTING, Desc = FIELDDESC_COMMONSETTING, Type = typeof(string)},
			new FieldInfo(){Name = FIELDNAME_MARKSETTING, Desc= FIELDDESC_MARKSETTING, Type= typeof(string)},
			new FieldInfo(){Name = FIELDNAME_ATTACHEDPARTSINFO, Desc = FIELDDESC_ATTACHEDPARTSINFO, Type=typeof(string)}
		};

		enum FIELD_TYPE
		{
			COMMON,
			MARK,
			ATTACHEDPARTS,
		};

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="addinId"></param>
		public FsrpcConstructionData(Guid addinId) : base(addinId, new Guid(GUID_EXTENSIBLESTORAGE), SCHEMA_NAME, _fieldStructs) 
		{
		}

		/// <summary>
		/// プロジェクト情報設定
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="projectSetting"></param>
		public void SetProjectSetting(Document doc, ProjectSettingModel projectSetting)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;
			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(projectInfo);

					SetCommonSetting(ref entity, projectSetting.CommonSetting);
					SetMarkSetting(ref entity, projectSetting.MarkSettingList);

					projectInfo.SetEntity(entity);
				}
				t.Commit();
			}

		}

		/// <summary>
		/// 共通情報設定
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="commonSetting"></param>
		public void SetCommonSetting(Document doc, CommonSettingModel commonSetting)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(projectInfo);

					SetCommonSetting(ref entity, commonSetting);

					projectInfo.SetEntity(entity);
				}
				t.Commit();
			}
		}

		/// <summary>
		/// エンティティに共通情報設定
		/// </summary>
		/// <param name="entity"></param>
		/// <param name="commonSetting"></param>
		void SetCommonSetting(ref Entity entity, CommonSettingModel commonSetting)
		{
			using (MemoryStream ms = new MemoryStream())
			using (StreamReader sr = new StreamReader(ms))
			{
				DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(CommonSettingModel));
				serializer.WriteObject(ms, commonSetting);
				ms.Position = 0;

				entity.Set<string>(FieldList[(int)FIELD_TYPE.COMMON], sr.ReadToEnd());
			}
		}

		/// <summary>
		/// 符号情報設定
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="elem"></param>
		/// <param name="markSettingList"></param>
		public void SetMarkSetting(Document doc, List<MarkSettingModel> markSettingList)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(projectInfo);

					SetMarkSetting(ref entity, markSettingList);

					projectInfo.SetEntity(entity);
				}
				t.Commit();
			}
		}

		/// <summary>
		/// エンティティに符号情報設定
		/// </summary>
		/// <param name="entity"></param>
		/// <param name="markSettingList"></param>
		void SetMarkSetting(ref Entity entity, List<MarkSettingModel> markSettingList)
		{
			using (MemoryStream ms = new MemoryStream())
			using (StreamReader sr = new StreamReader(ms))
			{
				DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<MarkSettingModel>));
				serializer.WriteObject(ms, markSettingList);
				ms.Position = 0;

				entity.Set<string>(FieldList[(int)FIELD_TYPE.MARK], sr.ReadToEnd());
			}
		}
		
		/// <summary>
		/// 先付部品情報設定
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="attachedPartModels"></param>
		public void SetAttachedPartsInfo(Document doc, List<AttachedPartModel> attachedPartModels)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(projectInfo);

					SetAttachedPartsInfo(ref entity, attachedPartModels);

					projectInfo.SetEntity(entity);
				}
				t.Commit();
			}
		}

		/// <summary>
		/// エンティティに先付部品情報設定
		/// </summary>
		/// <param name="entity"></param>
		/// <param name="attachedPartModels"></param>
		void SetAttachedPartsInfo(ref Entity entity, List<AttachedPartModel> attachedPartModels)
		{
			using (MemoryStream ms = new MemoryStream())
			using (StreamReader sr = new StreamReader(ms))
			{
				DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<AttachedPartModel>));
				serializer.WriteObject(ms, attachedPartModels);
				ms.Position = 0;

				entity.Set<string>(FieldList[(int)FIELD_TYPE.ATTACHEDPARTS], sr.ReadToEnd());
			}
		}


		/// <summary>
		/// プロジェクト情報取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public ProjectSettingModel GetProjectSetting(Document doc)
		{
			try
			{
				ProjectInfo projectInfo = doc.ProjectInformation;

				Entity entity = GetEntity(projectInfo, false);
				if (entity == null || entity.Schema == null)
					return null;

				ProjectSettingModel data = new ProjectSettingModel();

				data.CommonSetting = GetCommonSetting(entity);

				data.MarkSettingList = GetMarkSettingList(entity);

				data.CommonSetting.MarkSettingList = data.MarkSettingList;
				data.MarkSettingList.ForEach(x => x.Common = data.CommonSetting);

				return data;
			}
			catch(Exception)
			{
				return null;
			}
		}

		/// <summary>
		/// 共通情報取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public CommonSettingModel GetCommonSetting(Document doc)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			Entity entity = GetEntity(projectInfo, false);
			if (entity == null || entity.Schema == null)
				return null;

			return GetCommonSetting(entity);
		}

		/// <summary>
		/// エンティティから共通情報取得
		/// </summary>
		/// <param name="entity"></param>
		/// <returns></returns>
		CommonSettingModel GetCommonSetting(Entity entity)
		{
			try
			{
				CommonSettingModel data = new CommonSettingModel(null);

				using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.COMMON]))))
				using (StreamReader sr = new StreamReader(ms))
				{
					DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(CommonSettingModel));
					data = serializer.ReadObject(ms) as CommonSettingModel;
				}

				return data;
			}
			catch(Exception)
			{
				return null;
			}
		}

		/// <summary>
		/// 符号情報取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public List<MarkSettingModel> GetMarkSettingList(Document doc)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			Entity entity = GetEntity(projectInfo, false);
			if (entity == null || entity.Schema == null)
				return null;

			return GetMarkSettingList(entity);
		}

		/// <summary>
		/// エンティティから符号情報取得
		/// </summary>
		/// <param name="entity"></param>
		/// <returns></returns>
		List<MarkSettingModel> GetMarkSettingList(Entity entity)
		{
			try
			{
				List<MarkSettingModel> data = new List<MarkSettingModel>();

				using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.MARK]))))
				using (StreamReader sr = new StreamReader(ms))
				{
					DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<MarkSettingModel>));
					data = serializer.ReadObject(ms) as List<MarkSettingModel>;
				}
				return data;
			}
			catch(Exception)
			{
				return null;
			}
		}

		/// <summary>
		/// 先付部品情報取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public List<AttachedPartModel> GetAttachedPartsInfo(Document doc)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			Entity entity = GetEntity(projectInfo, false);
			if (entity == null || entity.Schema == null)
				return null;

			return GetAttachedPartsInfo(entity);
		}

		/// <summary>
		/// エンティティから先付部品情報取得
		/// </summary>
		/// <param name="entity"></param>
		/// <returns></returns>
		List<AttachedPartModel> GetAttachedPartsInfo(Entity entity)
		{
			try
			{
				List<AttachedPartModel> data = new List<AttachedPartModel>();

				using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.ATTACHEDPARTS]))))
				using (StreamReader sr = new StreamReader(ms))
				{
					DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<AttachedPartModel>));
					data = serializer.ReadObject(ms) as List<AttachedPartModel>;
				}
				return data;
			}
			catch (Exception)
			{
				return null;
			}
		}

	}
}
