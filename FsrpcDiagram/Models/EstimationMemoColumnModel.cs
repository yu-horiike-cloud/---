using System.Collections.Generic;

namespace FsrpcDiagram.Models
{
    public class EstimationMemoColumnModel
    {
        public const string HOOPTYPE_TIE = "2";      // 中子筋
        public const string HOOPTYPE_CLOSE = "";   // 溶接閉鎖型
        public const string HOOPPART_GENERAL = "一般";    // 帯筋（主筋部）
        public const string HOOPPART_JOINT = "継手";      // 帯筋（継手部）
        public const int MAX_REBARS = 20;
        public const int MAX_HOOPS = 30;
        public const int MAX_JOINTS = 10;
        public const int MAX_FIXEDPLATES = 10;
        public const int MAX_SHEARREBARS = 10;
        /// <summary>シート名</summary>
        public string SheetName;
        /// <summary>図面番号</summary>
        public string PcName;
        /// <summary>構造符号</summary>
        public string Mark;
        /// <summary>階</summary>
        public string LevelName;
        /// <summary>版名</summary>
        public string Location;
        /// <summary>主筋情報</summary>
        public List<EstimationMemoRebarModel> Rebars;
        /// <summary>HOOP/STRP情報</summary>
        public List<EstimationMemoHoopModel> Hoops;
        /// <summary>リンクジョイント/リレージョイント情報</summary>
        public List<EstimationMemoJointModel> Joints;
        /// <summary>機械式継手/定着PL情報</summary>
        public List<EstimationMemoFixedPlateModel> FixedPlates;
        /// <summary>貫通補強筋情報</summary>
        public List<EstimationMemoShearRebarModel> ShearRebars;

        public EstimationMemoColumnModel()
        {
            /*
            Rebars = new List<EstimationMemoRebarModel>(MAX_REBARS);
            Hoops = new List<EstimationMemoHoopModel>(MAX_HOOPS);
            Joints = new List<EstimationMemoJointModel>(MAX_JOINTS);
            FixedPlates = new List<EstimationMemoFixedPlateModel>(MAX_FIXEDPLATES);
            ShearRebars = new List<EstimationMemoShearRebarModel>(MAX_SHEARREBARS);
            //*/
        }

        public EstimationMemoColumnModel(string sheetName, string location, EstimationMemoColumnModel model)
        {
            SheetName = sheetName;
            PcName = model.PcName;
            Mark = model.Mark;
            LevelName = model.LevelName;
            Location = location;
            if (model.Rebars != null)
            {
                Rebars = new List<EstimationMemoRebarModel>(MAX_REBARS);
                for (int i = 0; i < model.Rebars.Count; i++)
                    Rebars.Add(new EstimationMemoRebarModel(model.Rebars[i]));
            }
            if (model.Hoops != null)
            {
                Hoops = new List<EstimationMemoHoopModel>(MAX_HOOPS);
                for (int i = 0; i < model.Hoops.Count; i++)
                    Hoops.Add(new EstimationMemoHoopModel(model.Hoops[i]));
            }
            if (model.Joints != null)
            {
                Joints = new List<EstimationMemoJointModel>(MAX_JOINTS);
                for (int i = 0; i < model.Joints.Count; i++)
                    Joints.Add(new EstimationMemoJointModel(model.Joints[i]));
            }
            if (model.FixedPlates != null)
            {
                FixedPlates = new List<EstimationMemoFixedPlateModel>(MAX_FIXEDPLATES);
                for (int i = 0; i < model.FixedPlates.Count; i++)
                    FixedPlates.Add(new EstimationMemoFixedPlateModel(model.FixedPlates[i]));
            }
            if (model.ShearRebars != null)
            {
                ShearRebars = new List<EstimationMemoShearRebarModel>(MAX_SHEARREBARS);
                for (int i = 0; i < model.ShearRebars.Count; i++)
                    ShearRebars.Add(new EstimationMemoShearRebarModel(model.ShearRebars[i]));
            }
        }
    }

    /// <summary>
    /// 主筋情報
    /// </summary>
    public class EstimationMemoRebarModel
    {
        /// <summary>形状</summary>
        public string Shape;
        /// <summary>部位</summary>
        public string Part;
        /// <summary>鋼種</summary>
        public string RebarType;
        /// <summary>径</summary>
        public string Diameter;
        /// <summary>寸法1</summary>
        public string Dimension1;
        /// <summary>寸法2</summary>
        public string Dimension2;
        /// <summary>寸法3</summary>
        public string Dimension3;
        /// <summary>寸法4</summary>
        public string Dimension4;
        /// <summary>嵌合マーク1</summary>
        public string Mark1;
        /// <summary>嵌合マーク2</summary>
        public string Mark2;
        /// <summary>本数</summary>
        public string Quantity;

        public EstimationMemoRebarModel()
        { 
        }

        public EstimationMemoRebarModel(EstimationMemoRebarModel model)
        {
            Shape = model.Shape;
            Part = model.Part;
            RebarType = model.RebarType;
            Diameter = model.Diameter;
            Dimension1 = model.Dimension1;
            Dimension2 = model.Dimension2;
            Dimension3 = model.Dimension3;
            Dimension4 = model.Dimension4;
            Mark1 = model.Mark1;
            Mark2 = model.Mark2;
            Quantity = model.Quantity;
        }
    }

    /// <summary>
    /// HOOP/STRP情報
    /// </summary>
    public class EstimationMemoHoopModel
    {
        /// <summary>タイプ・形状</summary>
        public string Type;
        /// <summary>部位</summary>
        public string Part;
        /// <summary>材質</summary>
        public string Material;
        /// <summary>径</summary>
        public string Diameter;
        /// <summary>曲げR</summary>
        public string CornerR;
        /// <summary>横寸法(A)</summary>
        public string DimensionA;
        /// <summary>縦寸法(B)</summary>
        public string DimensionB;
        /// <summary>寸法(C)</summary>
        public string DimensionC;
        /// <summary>寸法(D)</summary>
        public string DimensionD;
        /// <summary>寸法(E)</summary>
        public string DimensionE;
        /// <summary>寸法(F)</summary>
        public string DimensionF;
        /// <summary>枚数</summary>
        public string Quantity;

        public EstimationMemoHoopModel()
        {
        }

        public EstimationMemoHoopModel(EstimationMemoHoopModel model)
        {
            Type = model.Type;
            Part = model.Part;
            Material = model.Material;
            Diameter = model.Diameter;
            CornerR = model.CornerR;
            DimensionA = model.DimensionA;
            DimensionB = model.DimensionB;
            DimensionC = model.DimensionC;
            DimensionD = model.DimensionD;
            DimensionE = model.DimensionE;
            DimensionF = model.DimensionF;
            Quantity = model.Quantity;
        }
    }

    /// <summary>
    /// リンクジョイント/リレージョイント情報
    /// </summary>
    public class EstimationMemoJointModel
    {
        /// <summary></summary>
        public string Type;
        /// <summary></summary>
        public string Diameter;
        /// <summary></summary>
        public string RebarType;
        /// <summary></summary>
        public string DimensionA;
        /// <summary></summary>
        public string DimensionB;
        /// <summary></summary>
        public string DimensionC;
        /// <summary></summary>
        public string CornerAngle;
        /// <summary></summary>
        public string Quantity;

        public EstimationMemoJointModel()
        {
        }

        public EstimationMemoJointModel(EstimationMemoJointModel model)
        {
            Type = model.Type;
            Diameter = model.Diameter;
            RebarType = model.RebarType;
            DimensionA = model.DimensionA;
            DimensionB = model.DimensionB;
            DimensionC = model.DimensionC;
            CornerAngle = model.CornerAngle;
            Quantity = model.Quantity;
        }
    }

    /// <summary>
    /// 機械式継手/定着PL情報
    /// </summary>
    public class EstimationMemoFixedPlateModel
    {
        /// <summary>種類</summary>
        public string Type;
        /// <summary>径</summary>
        public string Diameter;
        /// <summary>数量</summary>
        public string Quantity;

        public EstimationMemoFixedPlateModel()
        {
        }

        public EstimationMemoFixedPlateModel(EstimationMemoFixedPlateModel model)
        {
            Type = model.Type;
            Diameter = model.Diameter;
            Quantity = model.Quantity;
        }
    }

    /// <summary>
    /// 貫通補強筋情報
    /// </summary>
    public class EstimationMemoShearRebarModel
    {
        /// <summary>種類</summary>
        public string Type;
        /// <summary>径</summary>
        public string Diameter;
        /// <summary>数量</summary>
        public string Quantity;

        public EstimationMemoShearRebarModel()
        {
        }

        public EstimationMemoShearRebarModel(EstimationMemoShearRebarModel model)
        {
            Type = model.Type;
            Diameter = model.Diameter;
            Quantity = model.Quantity;
        }
    }
}
