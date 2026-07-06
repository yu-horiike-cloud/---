using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.ExtensibleStorage
{
    class FsrpcHistoryData : ExtensibleStorageBase
    {
        static readonly string SCHEMA_NAME = nameof(FsrpcHistoryData);
        static readonly string FIELDNAME_HISTORYDATA = "HistoryData";
        static readonly string FIELDDESC_HISTORYDATA = "部材図の変更履歴情";
        static readonly string GUID_EXTENSIBLESTORAGE = "{C2454EAF-E84E-4642-A060-948A23E754C1}";
        static FieldInfo[] _fieldInfo = new FieldInfo[]
        {
            new FieldInfo(){Name = FIELDNAME_HISTORYDATA, Desc = FIELDDESC_HISTORYDATA, Type = typeof(string)},
        };
        enum FIELD_TYPE
        {
            HISTORYDATA,
        };

        public FsrpcHistoryData(Guid addinId) : base(addinId, new Guid(GUID_EXTENSIBLESTORAGE), SCHEMA_NAME, _fieldInfo)
        {
        }

        public void SetHistoryData(Document doc, PcColumnPlanHistoryDataViewModel model)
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
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PcColumnPlanHistoryDataViewModel));
                        serializer.WriteObject(ms, model);
                        ms.Position = 0;
                        entity.Set<string>(FieldList[(int)FIELD_TYPE.HISTORYDATA], sr.ReadToEnd());
                    }
                    projectInfo.SetEntity(entity);
                }
                t.Commit();
            }
        }

        public PcColumnPlanHistoryDataViewModel GetHistoryData(Document doc)
        {
            try
            {
                ProjectInfo projectInfo = doc.ProjectInformation;

                Entity entity = GetEntity(projectInfo, false);
                if (entity == null || entity.Schema == null)
                    return null;

                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(entity.Get<string>(FieldList[(int)FIELD_TYPE.HISTORYDATA]))))
                using (StreamReader sr = new StreamReader(ms))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PcColumnPlanHistoryDataViewModel));
                    PcColumnPlanHistoryDataViewModel data = serializer.ReadObject(ms) as PcColumnPlanHistoryDataViewModel;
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