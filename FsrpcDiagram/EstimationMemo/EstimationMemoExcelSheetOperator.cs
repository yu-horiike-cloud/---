using FsrpcDiagram.Models;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;

namespace FsrpcDiagram.EstimationMemo
{
    class EstimationMemoExcelSheetOperator : SheetManagerBase
    {
        const int INFO_START_COL_NO = 3;
        const int REBAR_START_ROW_NO = 8;
        const int HOOP_START_ROW_NO = 31;
        const int JOINT_START_ROW_NO = 64;
        const int FIXEDPLATE_START_ROW_NO = 77;
        const int SHEARREBAR_START_ROW_NO = 90;
        public EstimationMemoExcelSheetOperator(Worksheet sheet) : base(sheet)
        {
        }

        public bool ExportSheet(EstimationMemoColumnModel memo)
        {
            SetValue(memo.PcName, 1, INFO_START_COL_NO);
            SetValue(memo.Mark, 2, INFO_START_COL_NO);
            SetValue(memo.LevelName, 3, INFO_START_COL_NO);
            SetValue(memo.Location, 4, INFO_START_COL_NO);
            // 「主筋」部分
            for (int i = 0; i < memo.Rebars.Count; i++)
            {
                EstimationMemoRebarModel rebar = memo.Rebars[i];
                SetValue(rebar.Shape, REBAR_START_ROW_NO + i, 2);
                SetValue(rebar.Part, REBAR_START_ROW_NO + i, 3);
                SetValue(rebar.RebarType, REBAR_START_ROW_NO + i, 4);
                SetValue(rebar.Diameter, REBAR_START_ROW_NO + i, 5);
                SetValue(rebar.Dimension1, REBAR_START_ROW_NO + i, 6);
                SetValue(rebar.Dimension2, REBAR_START_ROW_NO + i, 7);
                SetValue(rebar.Dimension3, REBAR_START_ROW_NO + i, 8);
                SetValue(rebar.Dimension4, REBAR_START_ROW_NO + i, 9);
                SetValue(rebar.Mark1, REBAR_START_ROW_NO + i, 10);
                SetValue(rebar.Mark2, REBAR_START_ROW_NO + i, 11);
                SetValue(rebar.Quantity, REBAR_START_ROW_NO + i, 12);
            }
            // 「HOOP」部分
            for (int i = 0; i < memo.Hoops.Count; i++)
            {
                EstimationMemoHoopModel hoop = memo.Hoops[i];
                SetValue(hoop.Type, HOOP_START_ROW_NO + i, 2);
                SetValue(hoop.Part, HOOP_START_ROW_NO + i, 3);
                SetValue(hoop.Material, HOOP_START_ROW_NO + i, 4);
                SetValue(hoop.Diameter, HOOP_START_ROW_NO + i, 5);
                SetValue(hoop.CornerR, HOOP_START_ROW_NO + i, 6);
                SetValue(hoop.DimensionA, HOOP_START_ROW_NO + i, 7);
                SetValue(hoop.DimensionB, HOOP_START_ROW_NO + i, 8);
                SetValue(hoop.DimensionC, HOOP_START_ROW_NO + i, 9);
                SetValue(hoop.DimensionD, HOOP_START_ROW_NO + i, 10);
                SetValue(hoop.DimensionE, HOOP_START_ROW_NO + i, 11);
                SetValue(hoop.DimensionF, HOOP_START_ROW_NO + i, 12);
                SetValue(hoop.Quantity, HOOP_START_ROW_NO + i, 13);
            }
            // 「リンクジョイント/リレージョイント」部分
            if (memo.Joints != null)
            {
                for (int i = 0; i < memo.Joints.Count; i++)
                {
                    EstimationMemoJointModel joint = memo.Joints[i];
                    SetValue(joint.Type, JOINT_START_ROW_NO + i, 2);
                    SetValue(joint.Diameter, JOINT_START_ROW_NO + i, 3);
                    SetValue(joint.RebarType, JOINT_START_ROW_NO + i, 4);
                    SetValue(joint.DimensionA, JOINT_START_ROW_NO + i, 5);
                    SetValue(joint.DimensionB, JOINT_START_ROW_NO + i, 6);
                    SetValue(joint.DimensionC, JOINT_START_ROW_NO + i, 7);
                    SetValue(joint.CornerAngle, JOINT_START_ROW_NO + i, 8);
                    SetValue(joint.Quantity, JOINT_START_ROW_NO + i, 9);
                }
            }
            // 「機械式継手／定着PL」部分
            if (memo.FixedPlates != null)
            {
                for (int i = 0; i < memo.FixedPlates.Count; i++)
                {
                    EstimationMemoFixedPlateModel fixedPlate = memo.FixedPlates[i];
                    SetValue(fixedPlate.Type, FIXEDPLATE_START_ROW_NO + i, 2);
                    SetValue(fixedPlate.Diameter, FIXEDPLATE_START_ROW_NO + i, 3);
                    SetValue(fixedPlate.Quantity, FIXEDPLATE_START_ROW_NO + i, 4);
                }
            }
            // 「貫通補強筋」部分
            if (memo.ShearRebars != null)
            {
                for (int i = 0; i < memo.ShearRebars.Count; i++)
                {
                    EstimationMemoShearRebarModel shear = memo.ShearRebars[i];
                    SetValue(shear.Type, SHEARREBAR_START_ROW_NO + i, 2);
                    SetValue(shear.Diameter, SHEARREBAR_START_ROW_NO + i, 3);
                    SetValue(shear.Quantity, SHEARREBAR_START_ROW_NO + i, 4);
                }
            }
            return true;
        }
    }
}
