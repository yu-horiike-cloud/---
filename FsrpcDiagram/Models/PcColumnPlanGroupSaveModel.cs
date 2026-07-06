using FsrpcDiagram.UI.ViewModel;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;

namespace FsrpcDiagram.Models
{

    [DataContract]
    public class PcColumnPlanColumnSaveModel
    {
        /// <summary>
        /// 部材図で塩ビ向きが上下か
        /// </summary>
        [DataMember(Name = nameof(IsVinyDirectionTopAndBottom))]
        public bool IsVinyDirectionTopAndBottom;

        /// <summary>
        /// コーナーガード高さ
        /// </summary>
        [DataMember(Name = nameof(CornerGuardHeight))]
        public double CornerGuardHeight;

        /// <summary>
        /// 配置インサート情報
        /// PC部材図の向きに変換済み
        /// </summary>
        [DataMember(Name = nameof(PlacedInsertList))]
        public List<EditInsertViewModel> PlacedInsertList;

        /// <summary>
        /// 配置避雷導体用電線情報
        /// PC部材図の向きに変換済み
        /// </summary>
        [DataMember(Name = nameof(PlacedConductorData))]
        public EditConductorViewModel PlacedConductorData;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="insertList"></param>
        /// <param name="conductorData"></param>
        /// <param name="vinyUpAndTop"></param>
        /// <param name="cornerguardHeight"></param>
        public PcColumnPlanColumnSaveModel(List<EditInsertViewModel> insertList, EditConductorViewModel conductorData, bool vinyUpAndTop, double cornerguardHeight)
        {
            PlacedInsertList = insertList;
            PlacedConductorData = conductorData;
            IsVinyDirectionTopAndBottom = vinyUpAndTop;
            CornerGuardHeight = cornerguardHeight;
        }
    }

    [DataContract]
    public class PcColumnPlanGroupSaveModel
    {
        [DataMember(Name = nameof(ColumnData))]
        public PcColumnPlanColumnSaveModel ColumnData;

        [DataMember(Name = nameof(ColumnIdList))]
        public List<int> ColumnIdList;

        [DataMember(Name = nameof(PcColumnGroupName))]
        public string PcColumnGroupName;

        [DataMember(Name = nameof(PcColumnFilePath))]
        public string PcColumnFilePath;

        [DataMember(Name = nameof(LevelName))]
        public string LevelName;

        [DataMember(Name = nameof(HasHistory))]
        public bool HasHistory;

        #region 部材図更新処理時のテンポラリ情報　保存・復元されない
        public PcColumnPlanHistoryDataViewModel HistoryData;
        public HistoryPartData HistoryPart;
        /// <summary>
        /// 分割された場合、元の部材図ID
        /// </summary>
        public string DividedFromGroupId = string.Empty;

        /// <summary>
        /// 統合された場合、統合先の部材図ID
        /// </summary>
        public string CombinedToGroupId = string.Empty;

        /// <summary>
        /// 先付部品が編集された
        /// </summary>
        public bool IsEditAttachedParts = false;

        /// <summary>
        /// メンバに増減があった
        /// </summary>
        public bool IsEditMember = false;

        /// <summary>
        /// 更新後の部材図ID
        /// </summary>
        public string NewGroupId = string.Empty;


        public string SrcFilePath = string.Empty;
        #endregion

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="groupModel"></param>
        /// <param name="insertList"></param>
        /// <param name="conductorData"></param>
        /// <param name="groupName"></param>
        /// <param name="filePath"></param>
        /// <param name="levelName"></param>
        public PcColumnPlanGroupSaveModel(
            PcColumnPlanGroupModel groupModel,
            List<EditInsertViewModel> insertList,
            EditConductorViewModel conductorData,
            string groupName,
            string filePath,
            string levelName)
        {
            PcColumnPlanColumnModel columnLeader = groupModel.ColumnMemberList.First();

            ColumnData = new PcColumnPlanColumnSaveModel(
                insertList,
                conductorData,
                columnLeader.IsVinylDirectionTopAndBottomPcColumnPlan,
                columnLeader.CornerGuardHeightInnerUnit);
            ColumnIdList = (from PcColumnPlanColumnModel data in groupModel.ColumnMemberList
                            select data.Column.Id.IntegerValue).ToList();
            PcColumnGroupName = groupName;
            PcColumnFilePath = Path.GetFileName(filePath);
            LevelName = levelName;
            HistoryPart = new HistoryPartData();
        }
    }
}
