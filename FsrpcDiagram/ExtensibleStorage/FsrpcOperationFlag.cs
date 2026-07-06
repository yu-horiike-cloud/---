using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using FsrpcDiagram.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.ExtensibleStorage
{
	class FsrpcOperationFlag : ExtensibleStorageBase
	{
		static readonly string SCHEMA_NAME = nameof(FsrpcOperationFlag);

		static readonly string GUID_EXTENSIBLESTORAGE = "{9ED4F36E-0475-495B-9D50-D9BAA55DCD19}";

		static readonly string FILEDNAME_OPERATIONFLAG = "OperationFlag";
		static readonly string FIELDDESC_OPERATIONGLAG = "FSRPC図面作成で、処理実行フラグ情報を保持します。";

		static FieldInfo[] _fieldStructs = new FieldInfo[]
		{
			new FieldInfo() { Name = FILEDNAME_OPERATIONFLAG, Desc = FIELDDESC_OPERATIONGLAG, Type = typeof(string) }
		};

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="addinId"></param>
		public FsrpcOperationFlag(Guid addinId) : base(addinId, new Guid(GUID_EXTENSIBLESTORAGE), SCHEMA_NAME, _fieldStructs)
		{
		}

		enum FIELD_TYPE
		{
			OPERATIONFLAG,
		};

		/// <summary>
		/// 処理フラグ更新
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="operationFlag"></param>
		public void SetOperationFlag(Document doc, OperationFlagModel operationFlag)
		{
			ProjectInfo projectInfo = doc.ProjectInformation;
			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					Entity entity = GetEntity(projectInfo);

					using (MemoryStream ms = new MemoryStream())
					using (StreamReader sr = new StreamReader(ms))
					{
						DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(OperationFlagModel));
						serializer.WriteObject(ms, operationFlag);
						ms.Position = 0;

						entity.Set<string>(FieldList[(int)FIELD_TYPE.OPERATIONFLAG], sr.ReadToEnd());
					}
					projectInfo.SetEntity(entity);
				}
				t.Commit();
			}
		}

		/// <summary>
		/// 処理フラグ取得
		/// </summary>
		/// <param name="doc"></param>
		/// <returns></returns>
		public OperationFlagModel GetOperationFlag(Document doc)
		{
			try
			{
				ProjectInfo projectInfo = doc.ProjectInformation;

				Entity entity = GetEntity(projectInfo, false);
				if (entity == null || entity.Schema == null)
					return null;
				OperationFlagModel data = null;

				using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.OPERATIONFLAG]))))
				using (StreamReader rs = new StreamReader(ms))
				{
					DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(OperationFlagModel));
					data = serializer.ReadObject(ms) as OperationFlagModel;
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
