using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using FsrpcDiagram.UI.ViewModel;
using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace FsrpcDiagram.ExtensibleStorage
{
    class FsrpcRevisionData : ExtensibleStorageBase
    {
        static readonly string SCHEMA_NAME = nameof(FsrpcRevisionData);
        static readonly string FIELDNAME_REVISIONDATA = "RevisionData";
        static readonly string FIELDDESC_REVISIONDATA = "部材図の変更リビジョン情報";
        static readonly string GUID_EXTENSIBLESTORAGE = "{A25BEF1C-F49A-4494-943A-8CA53F81EEAE}";
        static FieldInfo[] _fieldInfo = new FieldInfo[]
        {
            new FieldInfo(){Name = FIELDNAME_REVISIONDATA, Desc = FIELDDESC_REVISIONDATA, Type = typeof(string)},
        };
        enum FIELD_TYPE
        {
            REVISIONDATA,
        };

        public FsrpcRevisionData(Guid addinId) : base(addinId, new Guid(GUID_EXTENSIBLESTORAGE), SCHEMA_NAME, _fieldInfo)
        {
        }

        public void SetRevisionData(Document doc, RevisionDataViewModel model)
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
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(RevisionDataViewModel));
                        serializer.WriteObject(ms, model);
                        ms.Position = 0;
                        entity.Set<string>(FieldList[(int)FIELD_TYPE.REVISIONDATA], sr.ReadToEnd());
                    }
                    projectInfo.SetEntity(entity);
                }
                t.Commit();
            }
        }

        public RevisionDataViewModel GetRevisionData(Document doc)
        {
            try
            {
                ProjectInfo projectInfo = doc.ProjectInformation;

                Entity entity = GetEntity(projectInfo, false);
                if (entity == null || entity.Schema == null)
                    return null;

                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.REVISIONDATA]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(RevisionDataViewModel));
                    RevisionDataViewModel data = serializer.ReadObject(ms) as RevisionDataViewModel;
                    for (int i = 0; i < data.RevisionList.Count; i++)
                    {
                        RevisionItemViewModel item = data.RevisionList[i];
                        item.CurrentVersion = data.CurrentRevision;
                    }
                    return data;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
