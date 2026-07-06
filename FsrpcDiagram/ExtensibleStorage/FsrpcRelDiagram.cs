using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using FsrpcDiagram.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;

namespace FsrpcDiagram.ExtensibleStorage
{
	/// <summary>
	/// 構造モデルと部材図の親子関係を保持する拡張ストレージ
	/// </summary>
	class FsrpcRelDiagram : ExtensibleStorageBase
	{
		static readonly string SCHEMA_NAME = nameof(FsrpcRelDiagram);

		static readonly string FIELDNAME_ISPARENT = "IsParent";
		static readonly string FIELDDESC_ISPARENT = "FSRPC図面作成で、元の構造モデルか否かのフラグを保持します。";

		static readonly string FIELDNAME_PARENTFILE = "ParentFile";
		static readonly string FIELDDESC_PARENTFILE = "FSRPC図面作成で、元の構造モデルのファイル名を保持します。";

		static readonly string FIELDNAME_CHILDLIST = "ChildList";
		static readonly string FIELDDESC_CHILDLIST = "FSRPC図面作成で、PC部材図情報をリストで保持します。";

		static readonly string GUID_EXTENSIBLESTORAGE = "{BE9BDBF3-B72A-44A4-A6B2-94A95AAF4B0A}";

		static FieldInfo[] _fieldInfo = new FieldInfo[]
		{
			new FieldInfo(){ Name = FIELDNAME_ISPARENT, Desc = FIELDDESC_ISPARENT, Type = typeof(string) },
			new FieldInfo(){ Name = FIELDNAME_PARENTFILE, Desc = FIELDDESC_PARENTFILE, Type = typeof(string) },
			new FieldInfo(){ Name = FIELDNAME_CHILDLIST, Desc = FIELDDESC_CHILDLIST, Type = typeof(string) },
		};

		enum FIELD_TYPE
		{
			ISPARENT,
			PARENTFILE,
			CHILDLIST,
		};


		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="addinId"></param>
		public FsrpcRelDiagram(Guid addinId) : base(addinId, new Guid(GUID_EXTENSIBLESTORAGE), SCHEMA_NAME, _fieldInfo)
		{
		}

		public void SetFsrpcRelDiagram(Document doc, bool isParent, string parentName, List<PcColumnPlanGroupSaveModel> childList)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;
			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(projectInfo);

					entity.Set<string>(FieldList[(int)FIELD_TYPE.ISPARENT], isParent ? "true" : "false");
					entity.Set<string>(FieldList[(int)FIELD_TYPE.PARENTFILE], parentName);

					if(childList != null)
					{
						using (MemoryStream ms = new MemoryStream())
						using (StreamReader sr = new StreamReader(ms))
						{
							DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<PcColumnPlanGroupSaveModel>));
							serializer.WriteObject(ms, childList);
							ms.Position = 0;

							entity.Set<string>(FieldList[(int)FIELD_TYPE.CHILDLIST], sr.ReadToEnd());
						}
					}

					projectInfo.SetEntity(entity);
				}
				t.Commit();
			}
		}

		/// <summary>
		/// 親プロジェクトか否かを取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public bool GetIsParent(Document doc)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			Entity entity = GetEntity(projectInfo, false);
			if (entity == null || entity.Schema == null)
				return true;        // セットされていない→部材部ではない→親

			return entity.Get<string>(FieldList[(int)FIELD_TYPE.ISPARENT]) == "true";			
		}

		/// <summary>
		/// 親プロジェクト名称を取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public string GetParentFileName(Document doc)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;

			Entity entity = GetEntity(projectInfo, false);
			if (entity == null || entity.Schema == null)
				return null;

			return entity.Get<string>(FieldList[(int)FIELD_TYPE.PARENTFILE]);			
		}

		/// <summary>
		/// PC部材図情報リストを取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public List<PcColumnPlanGroupSaveModel> GetChildList(Document doc)
		{
			try
			{
				ProjectInfo projectInfo = doc.ProjectInformation;

				Entity entity = GetEntity(projectInfo, false);
				if (entity == null || entity.Schema == null)
					return null;
				List<PcColumnPlanGroupSaveModel> data = null;

				using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.CHILDLIST]))))
				using (StreamReader rs = new StreamReader(ms))
				{
					DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<PcColumnPlanGroupSaveModel>));
					data = serializer.ReadObject(ms) as List<PcColumnPlanGroupSaveModel>;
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
