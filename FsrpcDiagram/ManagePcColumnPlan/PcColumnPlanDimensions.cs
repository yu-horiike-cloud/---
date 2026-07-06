using Autodesk.Revit.DB;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static FsrpcDiagram.Utils.Const;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    /// <summary>
    /// 先付部品の寸法とタグ作成クラス
    /// </summary>
    class PcColumnPlanDimensions : PcColumnPlanOpeationBase
    {
        #region 上面図
        /// <summary>
        /// 上面図　寸法⑤　D面配置の場合柱中央からの距離
        /// </summary>
        public readonly double TOP_INSERTDIMENSION_5_D_POS = UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters);

        /// <summary>
        /// 上面図　寸法⑤　A面配置の場合柱中央からの距離
        /// </summary>
        public readonly double TOP_INSERTDIMENSION_5_A_POS = -UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters);

        /// <summary>
        /// 上面図　寸法⑥　B面配置の場合柱中央からの距離
        /// </summary>
        public readonly double TOP_INSERTDIMENSION_6_B_POS = -UnitUtils.ConvertToInternalUnits(670, UnitTypeId.Millimeters);

        /// <summary>
        /// 上面図　寸法⑥　C面配置の場合柱中央からの距離
        /// </summary>
        public readonly double TOP_INSERTDIMENSION_6_C_POS = UnitUtils.ConvertToInternalUnits(670, UnitTypeId.Millimeters);
        #endregion

        #region 下面図
        /// <summary>
        /// 下面図　寸法⑦　A面配置の場合柱中央からの距離
        /// </summary>
        public readonly double BOTTOM_INSERTDIMENSION_7_A_POS = -UnitUtils.ConvertToInternalUnits(625, UnitTypeId.Millimeters);

        /// <summary>
        /// 下面図　寸法⑦　D面配置の場合柱中央からの距離
        /// </summary>
        public readonly double BOTTOM_INSERTDIMENSION_7_D_POS = UnitUtils.ConvertToInternalUnits(625, UnitTypeId.Millimeters);

        /// <summary>
        /// 下面図　寸法⑧　B面配置の場合柱中央からの距離
        /// </summary>
        public readonly double BOTTOM_INSERTDIMENSION_8_B_POS = -UnitUtils.ConvertToInternalUnits(820, UnitTypeId.Millimeters);

        /// <summary>
        /// 下面図　寸法⑧　C面配置の場合柱中央からの距離
        /// </summary>
        public readonly double BOTTOM_INSERTDIMENSION_8_C_POS = UnitUtils.ConvertToInternalUnits(625, UnitTypeId.Millimeters);

        /// <summary>
        /// 下面図　寸法⑨　柱中央からの距離(A面固定)
        /// </summary>
        readonly double BOTTOM_INSERTDIMENSION_9_POS = -UnitUtils.ConvertToInternalUnits(760, UnitTypeId.Millimeters);

        /// <summary>
        /// 下面図　寸法⑩　柱中央からの距離(B面固定)
        /// </summary>
        readonly double BOTTOM_INSERTDIMENSION_10_POS = -UnitUtils.ConvertToInternalUnits(970, UnitTypeId.Millimeters);

        #endregion

        /// <summary>
        /// 側面　インサート縦の寸法の柱中央からの距離
        /// </summary>
        readonly double SIDE_INSERTDIMENSION_ZDIR_ABSPOS = UnitUtils.ConvertToInternalUnits(950, UnitTypeId.Millimeters);

        readonly double SIDE_INSERTDIMENSION_ZDIR_INTERVAL = UnitUtils.ConvertToInternalUnits(150, UnitTypeId.Millimeters);

        /// <summary>
        /// 側面　インサート横の寸法　インサートからの距離
        /// </summary>
        readonly double SIDE_INSERTDIMENSION_HORI_POS = -UnitUtils.ConvertToInternalUnits(200, UnitTypeId.Millimeters);


        /// <summary>
        /// コーナーガード左の寸法　柱中央からの距離
        /// </summary>
        readonly double CORNERGUARDDIMENSIONLEFT_HORIPOS_FROMCLUMNCENTER = UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters);

        /// <summary>
        /// コーナーガード右の寸法　柱中央からの距離
        /// </summary>
        readonly double CORNERGUARDDIMENSIONRIGHT_HORIPOS_FROMCLUMNCENTER = UnitUtils.ConvertToInternalUnits(940, UnitTypeId.Millimeters);

        /// <summary>
        /// コーナーガード左のタグ位置　柱中央からの距離
        /// </summary>
        readonly double CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER = UnitUtils.ConvertToInternalUnits(700, UnitTypeId.Millimeters);

        /// <summary>
        /// コーナーガード右のタグ位置　柱中央からの距離
        /// </summary>
        readonly double CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER = UnitUtils.ConvertToInternalUnits(1040, UnitTypeId.Millimeters);

        /// <summary>
        /// コーナーガード　タグ位置　柱下端からの高さ
        /// </summary>
        readonly double CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM = UnitUtils.ConvertToInternalUnits(1500, UnitTypeId.Millimeters);

        /// <summary>
        /// コーナーガード　タグエルボ位置　柱下端からの高さ
        /// </summary>
        readonly double CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM = UnitUtils.ConvertToInternalUnits(900, UnitTypeId.Millimeters);

        /// <summary>
        /// 寸法に対して垂直に移動調整するサイズ
        /// </summary>
        readonly double INSERTDIMENSION_TEXT_MOVE_VER = UnitUtils.ConvertToInternalUnits(140, UnitTypeId.Millimeters);

        /// <summary>
        /// 寸法に対して平行に移動調整するサイズ
        /// インサートが2個並びの時のみか
        /// </summary>
        readonly double INSERTDIMENSION_TEXT_MOVE_HORI = UnitUtils.ConvertToInternalUnits(40, UnitTypeId.Millimeters);

        /// <summary>
        /// 帯筋寸法位置
        /// </summary>
        readonly double HOOPDIMENSION_VERPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters);
        readonly double HOOPDIMENSION_HORIPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(710, UnitTypeId.Millimeters);

        /// <summary>
        /// 主筋寸法位置
        /// </summary>
        readonly double MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE = UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters);
        readonly double MAINREBARDIMENSION_HORIPOS_FROMCOLUMNFACE = UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters);
        readonly double MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE_FORBOTTOMVIEW = UnitUtils.ConvertToInternalUnits(450, UnitTypeId.Millimeters);
        readonly double MAINREBARDIMENSION_HORIPOS_FROMCOLUMNFACE_FORBOTTOMVIEW = UnitUtils.ConvertToInternalUnits(450, UnitTypeId.Millimeters);

        readonly double MAINREBARDIMENSION_TEXT_MOVE = UnitUtils.ConvertToInternalUnits(140, UnitTypeId.Millimeters);

        readonly double MAINREBARDIMENSION_TEXT_1ST_ADJUST = UnitUtils.ConvertToInternalUnits(30, UnitTypeId.Millimeters);
        readonly double MAINREBARDIMENSION_TEXT_2ND_ADJUST = UnitUtils.ConvertToInternalUnits(20, UnitTypeId.Millimeters);
        readonly double MAINREBARDIMENSION_TEXT_CENTER_ADJUST = UnitUtils.ConvertToInternalUnits(30, UnitTypeId.Millimeters);

        /// <summary>
        /// スリーブ寸法位置
        /// </summary>
        readonly double SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(710, UnitTypeId.Millimeters);
        readonly double SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(710, UnitTypeId.Millimeters);
        readonly double SLEEVEDIMENSION_FROM_BASEELEMENTLEVEL = UnitUtils.ConvertToInternalUnits(180, UnitTypeId.Millimeters);

        readonly double SLEEVEDIMENSION_TEXT_MOVE = UnitUtils.ConvertToInternalUnits(140, UnitTypeId.Millimeters);

        readonly double SLEEVEDIMENSION_TEXT_1ST_ADJUST = UnitUtils.ConvertToInternalUnits(40, UnitTypeId.Millimeters);
        readonly double SLEEVEDIMENSION_TEXT_2ND_ADJUST = UnitUtils.ConvertToInternalUnits(35, UnitTypeId.Millimeters);
        readonly double SLEEVEDIMENSION_TEXT_3RD_ADJUST = UnitUtils.ConvertToInternalUnits(30, UnitTypeId.Millimeters);
        readonly double SLEEVEDIMENSION_TEXT_CENTER_ADJUST = UnitUtils.ConvertToInternalUnits(25, UnitTypeId.Millimeters);

        readonly string INSERT_REFERENCENAME_CENTER_VER = "中心(左/右)";
        readonly string INSERT_REFERENCENAME_CENTER_HORI = "中心(正面/背面)";

        /// <summary>
        /// 先付部品タグファミリ名称
        /// </summary>
        readonly string ATTACHEDPARTS_TAG_TYPENAME = "F一般モデルタグ_部品番号";

        /// <summary>
        /// 避雷導体用電線タグ名称
        /// </summary>
        readonly string CONDUCTOR_LENGTHTAG_FAMILYNAME = "F電気機器タグ_長さ";
        readonly string CONDUCTOR_LENGTHTAG_TOP_TYPENAME = "天端付けタグ";
        readonly string CONDUCTOR_LENGTHTAG_BOTTOM_TYPENAME = "下端付けタグ";
        readonly string CONDUCTOR_VOID_TYPENAME = "F電気機器タグ_欠込み";

        /// <summary>
        /// 上面図　インサートタグ位置
        /// </summary>
        readonly XYZ TOP_INSERTAG_POS = new XYZ(
            UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters),
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters), 0);

        /// <summary>
        /// 上面図　インサートタグ引き出し線エルボ位置
        /// </summary>
        readonly XYZ TOP_INSERTTAG_ELBOW = new XYZ(
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters),
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters), 0);

        /// <summary>
        /// 下面図　インサートタグ位置　長方形形状
        /// </summary>
        readonly XYZ BOTTOM_INSERTTAG_RECT_POS = new XYZ(
            UnitUtils.ConvertToInternalUnits(-1000, UnitTypeId.Millimeters),
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters), 0);

        /// <summary>
        /// 下面図　インサートタグ引き出し線エルボ位置　長方形形状
        /// </summary>
        readonly XYZ BOTTOM_INSERTTAG_RECT_ELBOW = new XYZ(
            UnitUtils.ConvertToInternalUnits(-800, UnitTypeId.Millimeters),
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters), 0);

        /// <summary>
        /// 下面図　インサートタグ位置　ダイヤ形状
        /// </summary>
        readonly XYZ BOTTOM_INSERTTAG_DIA_POS = new XYZ(
            UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters),
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters), 0);

        /// <summary>
        /// 下面図　インサートタグ引き出し線エルボ位置　ダイヤ形状
        /// </summary>
        readonly XYZ BOTTOM_INSERTTAG_DIA_ELBOW = new XYZ(
            UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters),
            UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters), 0);

        /// <summary>
        /// 側面図　先付部品タグ位置　柱中心からの距離
        /// </summary>
        readonly double ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER = UnitUtils.ConvertToInternalUnits(700, UnitTypeId.Millimeters);
        readonly double ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE = UnitUtils.ConvertToInternalUnits(500, UnitTypeId.Millimeters);

        /// <summary>
        /// 先付部品タグ　タグ位置から引き出し線エルボ位置までの長さ
        /// </summary>
        readonly double ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH = UnitUtils.ConvertToInternalUnits(200, UnitTypeId.Millimeters);

        /// <summary>
        /// 避雷導体用電線　先付部品タグ　柱上端からの距離
        /// </summary>
        readonly double CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP = UnitUtils.ConvertToInternalUnits(800, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_ATTACHEDTAG_LEADER_VERPOS_FROMCOLUMNTOP = UnitUtils.ConvertToInternalUnits(400, UnitTypeId.Millimeters);

        /// <summary>
        /// 避雷導体用電線　天端付けタグ　柱上端からの距離
        /// </summary>
        //readonly double CONDUCTOR_TOPTAG_HORIPOS_FROMCOLUMNTOP = UnitUtils.ConvertToInternalUnits(700, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP = UnitUtils.ConvertToInternalUnits(500, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_TOPTAG_LEADER_VERPOS_FROMCOLUMNTOP = UnitUtils.ConvertToInternalUnits(100, UnitTypeId.Millimeters);

        /// <summary>
        /// 避雷導体用電線　下端付けタグ　柱下端からの距離
        /// </summary>
        readonly double CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(1500, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM = -UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_BOTTOMTAG_ELBOWLENGTH = UnitUtils.ConvertToInternalUnits(500, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_BOTTOMTAG_LEADER_VERPOS_FROMCOLUMNBOTTOM = -UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters);

        /// <summary>
        /// 避雷導体用電線　欠込みタグ　柱下端からの距離
        /// </summary>
        readonly double CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(1500, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM = -UnitUtils.ConvertToInternalUnits(200, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_VOIDTAG_ELBOWLENGTH = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_VOIDTAG_LEADER_VERPOS_FROMCOLUMNBOTTOM = UnitUtils.ConvertToInternalUnits(100, UnitTypeId.Millimeters);

        readonly double CUTOFF_DIMENSION_HORIPOS_FROMCOLUMNCENTER = UnitUtils.ConvertToInternalUnits(733, UnitTypeId.Millimeters);

        /// <summary>
        /// 避雷導体用電線寸法オフセット
        /// </summary>
        readonly double CONDUCTOR_DIMENSION_A_OFFSET = UnitUtils.ConvertToInternalUnits(180, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_DIMENSION_B_OFFSET = UnitUtils.ConvertToInternalUnits(40, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_DIMENSION_C_OFFSET = UnitUtils.ConvertToInternalUnits(160, UnitTypeId.Millimeters);
        readonly double CONDUCTOR_DIMENSION_D_OFFSET = UnitUtils.ConvertToInternalUnits(140, UnitTypeId.Millimeters);

        readonly string COLUMN_REFERENCENAME_REBARTOP = "主筋上端参照面";
        readonly string COLUMN_REFERNECENAME_REBARBOTTOM = "主筋下端参照面";

        readonly string REBAR_REFERENCENAME_UPPERCUTOF_BOTTOM = "最上層中止まり筋参照面";
        readonly string REBAR_REFERENCENAME_LOWERVUTOFF_TOP = "中止まり筋参照面";



        readonly string JOINT_REFERENCENAME_CENTER_VER = "中心(左/右)";
        readonly string JOINT_REFERENCENAME_CENTER_HORI = "中心(正面/背面)";

        readonly string[] JOINT_REFERENCENAME_XLEFT =
        {
            "左側1-1参照面",
            "左側1-2中央",
            "左側2-1参照面",
            "左側2-3中央",
            "左側3-1参照面",
            "左側3-4中央",
            "左側4-1参照面",
        };

        readonly string[] JOINT_REFERENCENAME_XRIGHT =
        {
            "右側1-1参照面",
            "右側1-2中央",
            "右側2-1参照面",
            "右側2-3中央",
            "右側3-1参照面",
            "右側3-4中央",
            "右側4-1参照面",
        };

        readonly string[] JOINT_REFERENCENAME_YTOP =
        {
            "下側1-1参照面",
            "下側1-2中央",
            "下側1-2参照面",
            "下側2-3中央",
            "下側1-3参照面",
            "下側3-4中央",
            "下側1-4参照面",
        };

        readonly string[] JOINT_REFERENCENAME_YBOTTOM =
        {
            "上側1-1参照面",
            "上側1-2中央",
            "上側1-2参照面",
            "上側2-3中央",
            "上側1-3参照面",
            "上側3-4中央",
            "上側1-4参照面",
        };

        readonly string HOOP_REFERENCENAME_XPLUS = "帯筋X+";
        readonly string HOOP_REFERENCENAME_XMINUS = "帯筋X-";
        readonly string HOOP_REFERENCENAME_YPLUS = "帯筋Y+";
        readonly string HOOP_REFERENCENAME_YMINUS = "帯筋Y-";

        ViewPlan _viewTopSection;       // 柱頭部断面図
        ViewPlan _viewMiddleSection;    // 中間部断面図
        View3D _viewSleeve;             // スリーブ部断面図
        View3D _viewBottom;             // 下面図
        ViewPlan _viewTop;              // 上面図
        View3D _viewInout;              // 注入排出管配置図

        ViewSection _viewRebar;     // 配筋図
        ViewSection _viewA;         // A
        ViewSection _viewB;         // B
        ViewSection _viewC;         // C
        ViewSection _viewD;         // D
        //ViewSection _viewDIn;       // D内側

        ViewSheet _sheet;           // 部材図シート

        Grid _horiGrid;
        Grid _verGrid;

        List<EditInsertViewModel> _placedInsertList;

        EditConductorViewModel _placedCondutorData;
        Element _conductor;
        FamilyInstance _conductorFamily;

        COLUMN_FACE _conductorHost;

        /// <summary>
        /// 柱の位置
        /// </summary>
        XYZ _columnPos;

        /// <summary>
        /// 配置インサートリスト
        /// </summary>
        List<FamilyInstance> _insertList;

        FamilyInstance _cornerAb;
        FamilyInstance _cornerAc;
        FamilyInstance _cornerBd;
        FamilyInstance _cornerCd;

        /// <summary>
        /// 柱の6面
        /// </summary>
        List<PlanarFace> _columnFaces;

        FamilySymbol _attachedPartsTagSymbol;

        /// <summary>
        /// 主筋セット
        /// </summary>
        FamilyInstance _mainRebarSet;

        /// <summary>
        /// 継手セット
        /// </summary>
        FamilyInstance _jointSet;

        Dictionary<string, XYZ> _fittingImagePosMap;

        Level _baseElementLevel;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="doc"></param>
        public PcColumnPlanDimensions(Document doc, FamilyInstance ab, FamilyInstance ac, FamilyInstance bd, FamilyInstance cd, Dictionary<string, XYZ> fittingImagePosMap, Level level) : base(doc)
        {
            // 寸法作成・更新するビューを取得
            _viewTopSection = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWPLANNAME_TOPSECTION, typeof(ViewPlan)) as ViewPlan;
            _viewMiddleSection = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWPLANNAME_MIDDLESECTION, typeof(ViewPlan)) as ViewPlan;
            _viewSleeve = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWPLANNAME_SLEEVESECTION, typeof(View3D)) as View3D;
            _viewBottom = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWPLANNAME_BOTTOM, typeof(View3D)) as View3D;
            _viewTop = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWPLANNAME_TOP, typeof(ViewPlan)) as ViewPlan;
            _viewInout = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWPLANNAME_INOUTPLACEMENT, typeof(View3D)) as View3D;

            _viewRebar = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWSECTIONNAME_REBARPLACEMENT, typeof(ViewSection)) as ViewSection;
            _viewA = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWSECTIONNAME_A, typeof(ViewSection)) as ViewSection;
            _viewB = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWSECTIONNAME_B, typeof(ViewSection)) as ViewSection;
            _viewC = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWSECTIONNAME_C, typeof(ViewSection)) as ViewSection;
            _viewD = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWSECTIONNAME_D, typeof(ViewSection)) as ViewSection;
            //_viewDIn = Utilities.GetViewByName(doc, PCCOLUMNPLAN_VIEWSECTIONNAME_D_INNER, typeof(ViewSection)) as ViewSection;

            _sheet = Utilities.GetViewByName(doc, PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;

            // 通芯取得
            _horiGrid = Utilities.GetGridList(_doc, true, false).Find(x => x.Name == "X" || x.Name == "Y");
            _verGrid = Utilities.GetGridList(_doc, false, false).Find(x => x.Name == "X" || x.Name == "Y");

            // インサート情報取得
            _placedInsertList = App.thisApp.FsrpcColumnData.GetInsertData(_doc, _column);

            // 避雷導体用電線情報取得
            _placedCondutorData = App.thisApp.FsrpcColumnData.GetConductorData(_doc, _column);

            // 避雷導体用電線が有るか否か、ある場合はどの面か
            if (_placedCondutorData != null)
            {
                _conductor = doc.GetElement(new ElementId(_placedCondutorData.ElementIdList.First()));
                if (_conductor != null)
                    _conductorHost = GetPcColumnFaceTypeByName(_conductor.LookupParameter(ATTACHEDPARTS_PARAM_HOSTFACE).AsString());
                _conductorFamily = GetConductor();
            }

            _columnPos = (_column.Location as LocationPoint).Point;

            _insertList = GetInsertInstanceList();

            _cornerAb = ab;
            _cornerAc = ac;
            _cornerBd = bd;
            _cornerCd = cd;

            _columnFaces = ColumnUtilities.GetColumnFaces(_column);

            _attachedPartsTagSymbol = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_GenericModelTags, ATTACHEDPARTS_TAG_TYPENAME);

            _mainRebarSet = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_StructConnections, PCCOLUMNPLAN_MAINREBARSET_FAMILYNAME).First();

            _jointSet = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_StructConnections, PCCOLUMNPLAN_JOINTSET_FAMILYNAME).First();

            _fittingImagePosMap = fittingImagePosMap;

            _baseElementLevel = level;
        }

        /// <summary>
        /// 主筋の寸法調整
        /// スリーブ部断面図、注入排出管配置図→2-2の向き調整が必要。
        /// </summary>
        /// <param name="columnLeader"></param>
        /// <param name="bUpdate">先付部品のみ対応</param>
        /// <returns></returns>
        public bool Execute(PcColumnPlanColumnModel columnLeader, bool bUpdate)
        {
            try
            {
                using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_CREATE_DIMENSION))
                {
                    t.Start();

                    if (!bUpdate)
                    {
                        // コーナーガードタグの更新
                        if (!UpdateCornerguard())
                        {
                            t.RollBack();
                            return false;
                        }
                    }

                    // インサートの寸法・タグ更新
                    // 上面図
                    if (!CreateForTopBottomView(ATTACHEDPARTS_FACE_TYPE.TOP))
                    {
                        t.RollBack();
                        return false;
                    }
                    // 下面図
                    if (!CreateForTopBottomView(ATTACHEDPARTS_FACE_TYPE.BOTTOM))
                    {
                        t.RollBack();
                        return false;
                    }
                    // 側面
                    if (!CreateForSideView())
                    {
                        t.RollBack();
                        return false;
                    }

                    if (_conductor != null)
                    {
                        // 避雷導体用電線のタグ
                        if (!CreateConductorTag())
                        {
                            t.RollBack();
                            return false;
                        }

                        // 避雷導体用電線の寸法
                        if (!UpdateConductorDimension())
                        {
                            t.RollBack();
                            return false;
                        }
                    }

                    if (!bUpdate)
                    {
                        // 柱頭部断面図・中間部断面図の帯筋寸法
                        if (!UpdateHoopDimension())
                        {
                            t.RollBack();
                            return false;
                        }

                        // 柱頭部断面図・中間部断面図・下端図の主筋寸法
                        if (!UpdateMainRebarDimension(columnLeader))
                        {
                            t.RollBack();
                            return false;
                        }

                        // スリーブ部断面図の寸法更新
                        if (!UpdateSleeveDimension(columnLeader))
                        {
                            t.RollBack();
                            return false;
                        }

                        // 注入排出管配置図の寸法更新
                        if (!UpdateInOutDimemsion(columnLeader))
                        {
                            t.RollBack();
                            return false;
                        }

                        // 配筋図の寸法更新
                        if (!UpdateRebarCuttoffDimension(columnLeader))
                        {
                            t.RollBack();
                            return false;
                        }

                        // 配筋図のスリープ寸法更新
                        if (!UpdateViewRebarDimension(columnLeader))
                        {
                            t.RollBack();
                            return false;
                        }

                    }

                    // 面取りの非表示
                    if (!columnLeader.IsChamfering)
                    {
                        try
                        {
                            List<FamilyInstance> list = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_GenericModel, Const.PCCOLUMNPLAN_CHAMFERING_FAMILYTYPENAME);
                            if (list.Count >  0)
                            {
                                _viewSleeve.HideElements(list.Select(i => i.Id).ToArray());
                                _viewInout.HideElements(list.Select(i => i.Id).ToArray());
                            }                            
                        }
                        catch (Exception e)
                        {
                            t.RollBack();
                            return false;
                        }
                    }

                    // 納まり図更新
                    if (!UpdateFittingImageViewport())
                    {
                        t.RollBack();
                        return false;
                    }


                    t.Commit();
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }


        #region 上面図・下面図
        bool CreateForTopBottomView(ATTACHEDPARTS_FACE_TYPE faceType)
        {
            // インサート
            if (_placedInsertList == null || _placedInsertList.Count == 0)
                return true;

            List<EditInsertViewModel> insertList = _placedInsertList.FindAll(x => x.FaceType == (int)faceType).ToList();

            if (insertList == null || insertList.Count == 0)
                return true;

            bool bTag = true;
            foreach (EditInsertViewModel insertData in insertList)
            {
                switch ((INSERT_TOPBOTTOM_PLACE_TYPE)insertData.TopBottomPlaceType)
                {
                    case INSERT_TOPBOTTOM_PLACE_TYPE.ONE:
                        if (!CreateForTopBottomViewOne(insertData, faceType, bTag))
                            return false;
                        bTag = false;
                        break;
                    case INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI:
                        if (!CreateForTopBottomViewTwoHori(insertData, faceType, bTag))
                            return false;
                        bTag = false;
                        break;
                    case INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER:
                        if (!CreateForTopBottomViewTwoVer(insertData, faceType, bTag))
                            return false;
                        bTag = false;
                        break;
                    case INSERT_TOPBOTTOM_PLACE_TYPE.FOUR:
                        if (!CreateForTopBottomViewFour(insertData, faceType))
                            return false;
                        break;
                }
            }
            return true;

        }

        /// <summary>
        /// 上面図・下面図　単一配置の寸法作成
        /// </summary>
        /// <param name="insertData"></param>
        /// <param name="faceType"></param>
        /// <returns></returns>
        bool CreateForTopBottomViewOne(EditInsertViewModel insertData, ATTACHEDPARTS_FACE_TYPE faceType, bool bTag)
        {
            try
            {
                View view = null;
                if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    view = _viewTop;
                else
                    view = _viewBottom;

                FamilyInstance insert = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[0]);
                // X方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑤
                        // 避雷導体用電線がD面→寸法⑤はA面に作成
                        // 避雷導体用電線がないもしくはD面以外→寸法⑤はD面に作成
                        bool bA = _conductor != null && _conductorHost == COLUMN_FACE.SIDE3;
                        pos = bA ? TOP_INSERTDIMENSION_5_A_POS : TOP_INSERTDIMENSION_5_D_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑨→A面固定
                        pos = BOTTOM_INSERTDIMENSION_9_POS;
                    }
                    if (insertData.TopBottomInput.HoriPos != 0)     // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                insert.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER),
                                new Reference(_verGrid) });

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X + insertData.TopBottomInput.HoriPosInnerUnit, _columnPos.Y + pos, 0),
                            new XYZ(_columnPos.X, _columnPos.Y + pos, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }
                }
                // Y方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑥
                        // 避雷導体用電線がB面→寸法⑥はC面に作成
                        // 避雷導体用電線がないもしくはB面以外→寸法⑥はB面に作成
                        bool bC = _conductor != null && _conductorHost == COLUMN_FACE.SIDE4;
                        pos = bC ? TOP_INSERTDIMENSION_6_C_POS : TOP_INSERTDIMENSION_6_B_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑩→B面固定
                        pos = BOTTOM_INSERTDIMENSION_10_POS;
                    }
                    if (insertData.TopBottomInput.VerPos != 0)       // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                insert.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI),
                                new Reference(_horiGrid) });

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X + pos, _columnPos.Y + insertData.TopBottomInput.VerPosInnerUnit, 0),
                            new XYZ(_columnPos.X + pos, _columnPos.Y, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }
                }

                if (bTag)
                {
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                        CreateTag(view, new Reference(insert), _columnPos + TOP_INSERTAG_POS, _columnPos + TOP_INSERTTAG_ELBOW);
                    else
                        CreateTag(view, new Reference(insert), _columnPos + BOTTOM_INSERTTAG_DIA_POS, _columnPos + BOTTOM_INSERTTAG_DIA_ELBOW);
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 上面図・下面図　左右に2つ配置の寸法作成
        /// </summary>
        /// <param name="insertData"></param>
        /// <param name="faceType"></param>
        /// <returns></returns>
        bool CreateForTopBottomViewTwoHori(EditInsertViewModel insertData, ATTACHEDPARTS_FACE_TYPE faceType, bool bTag)
        {
            try
            {
                View view = null;
                if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    view = _viewTop;
                else
                    view = _viewBottom;

                FamilyInstance right = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[0]);
                FamilyInstance left = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[1]);

                bool rightTagTarget = (right.Location as LocationPoint).Point.X > (left.Location as LocationPoint).Point.X;
                // X方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑤
                        // 避雷導体用電線がD面→寸法⑤はA面に作成
                        // 避雷導体用電線がないもしくはD面以外→寸法⑤はD面に作成
                        bool bA = _conductor != null && _conductorHost == COLUMN_FACE.SIDE3;
                        pos = bA ? TOP_INSERTDIMENSION_5_A_POS : TOP_INSERTDIMENSION_5_D_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑨→A面固定
                        pos = BOTTOM_INSERTDIMENSION_9_POS;
                    }

                    //if (insertData.TopBottomInput.HoriPos != 0)     // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                left.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER),
                                new Reference(_verGrid),
                                right.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER)});

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X - insertData.TopBottomInput.HoriPosInnerUnit, _columnPos.Y + pos, 0),
                            new XYZ(_columnPos.X + insertData.TopBottomInput.HoriPosInnerUnit, _columnPos.Y + pos, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }
                }
                // Y方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑥
                        // 避雷導体用電線がB面→寸法⑥はC面に作成
                        // 避雷導体用電線がないもしくはB面以外→寸法⑥はB面に作成
                        bool bC = _conductor != null && _conductorHost == COLUMN_FACE.SIDE4;
                        pos = bC ? TOP_INSERTDIMENSION_6_C_POS : TOP_INSERTDIMENSION_6_B_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑩→B面固定
                        pos = BOTTOM_INSERTDIMENSION_10_POS;
                    }
                    if (insertData.TopBottomInput.VerPos != 0)       // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                left.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI),
                                new Reference(_horiGrid) });

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X + pos, _columnPos.Y + insertData.TopBottomInput.VerPosInnerUnit, 0),
                            new XYZ(_columnPos.X + pos, _columnPos.Y, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }
                }

                if (bTag)
                {
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                        CreateTag(view, new Reference(rightTagTarget ? right : left), _columnPos + TOP_INSERTAG_POS, _columnPos + TOP_INSERTTAG_ELBOW);
                    else
                        CreateTag(view, new Reference(rightTagTarget ? right : left), _columnPos + BOTTOM_INSERTTAG_DIA_POS, _columnPos + BOTTOM_INSERTTAG_DIA_ELBOW);
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 上面図・下面図　上下に2つ配置の寸法作成
        /// </summary>
        /// <param name="insertData"></param>
        /// <returns></returns>
        bool CreateForTopBottomViewTwoVer(EditInsertViewModel insertData, ATTACHEDPARTS_FACE_TYPE faceType, bool bTag)
        {
            try
            {
                View view = null;
                if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    view = _viewTop;
                else
                    view = _viewBottom;

                FamilyInstance top = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[0]);
                FamilyInstance bottom = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[1]);

                bool isTopTagTarget = (top.Location as LocationPoint).Point.Y > (bottom.Location as LocationPoint).Point.Y;

                // X方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑤
                        // 避雷導体用電線がD面→寸法⑤はA面に作成
                        // 避雷導体用電線がないもしくはD面以外→寸法⑤はD面に作成
                        bool bA = _conductor != null && _conductorHost == COLUMN_FACE.SIDE3;
                        pos = bA ? TOP_INSERTDIMENSION_5_A_POS : TOP_INSERTDIMENSION_5_D_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑨→A面固定
                        pos = BOTTOM_INSERTDIMENSION_9_POS;
                    }

                    if (insertData.TopBottomInput.HoriPos != 0)     // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                top.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER),
                                new Reference(_verGrid)});

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X + insertData.TopBottomInput.HoriPosInnerUnit, _columnPos.Y + pos, 0),
                            new XYZ(_columnPos.X, _columnPos.Y + pos, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }
                }
                // Y方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑥
                        // 避雷導体用電線がB面→寸法⑥はC面に作成
                        // 避雷導体用電線がないもしくはB面以外→寸法⑥はB面に作成
                        bool bC = _conductor != null && _conductorHost == COLUMN_FACE.SIDE4;
                        pos = bC ? TOP_INSERTDIMENSION_6_C_POS : TOP_INSERTDIMENSION_6_B_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑩→B面固定
                        pos = BOTTOM_INSERTDIMENSION_10_POS;
                    }
                    //if (insertData.TopBottomInput.VerPos != 0)       // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                bottom.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI),
                                new Reference(_horiGrid),
                                top.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI)});

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X + pos, _columnPos.Y - insertData.TopBottomInput.VerPosInnerUnit, 0),
                            new XYZ(_columnPos.X + pos, _columnPos.Y + insertData.TopBottomInput.VerPosInnerUnit, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }

                    if (bTag)
                    {
                        if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                            CreateTag(view, new Reference(isTopTagTarget ? top : bottom), _columnPos + TOP_INSERTAG_POS, _columnPos + TOP_INSERTTAG_ELBOW);
                        else
                            CreateTag(view, new Reference(isTopTagTarget ? top : bottom), _columnPos + BOTTOM_INSERTTAG_DIA_POS, _columnPos + BOTTOM_INSERTTAG_DIA_ELBOW);
                    }
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 上面図　上下左右に4つ配置の寸法作成
        /// </summary>
        /// <param name="insertData"></param>
        /// <returns></returns>
        bool CreateForTopBottomViewFour(EditInsertViewModel insertData, ATTACHEDPARTS_FACE_TYPE faceType)
        {
            try
            {
                View view = null;
                if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    view = _viewTop;
                else
                    view = _viewBottom;

                FamilyInstance rightTop = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[0]);
                FamilyInstance leftTop = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[1]);
                FamilyInstance rightBottom = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[2]);
                FamilyInstance leftBottom = _insertList.Find(x => x.Id.IntegerValue == insertData.ElementIdList[3]);

                // X方向寸法
                {
                    double pos = 0;
                    XYZ textMove = null;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑤
                        // 避雷導体用電線がD面→寸法⑤はA面に作成
                        // 避雷導体用電線がないもしくはD面以外→寸法⑤はD面に作成
                        bool bA = _conductor != null && _conductorHost == COLUMN_FACE.SIDE3;
                        pos = bA ? TOP_INSERTDIMENSION_5_A_POS : TOP_INSERTDIMENSION_5_D_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑦				
                        // 避雷導体用電線がA面→寸法⑦はD面に作成
                        // 避雷導体用電線がないもしくはA面以外→寸法⑦はA面に作成
                        bool bD = (_conductor != null && _conductorHost == COLUMN_FACE.SIDE1);
                        pos = bD ? BOTTOM_INSERTDIMENSION_7_D_POS : BOTTOM_INSERTDIMENSION_7_A_POS;
                        textMove = bD ? new XYZ(0, -INSERTDIMENSION_TEXT_MOVE_VER, 0) : null;
                    }
                    //if (insertData.TopBottomInput.HoriPos != 0)     // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                leftBottom.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER),
                                new Reference(_verGrid),
                                rightBottom.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER)});

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X - insertData.TopBottomInput.HoriPosInnerUnit, _columnPos.Y + pos, 0),
                            new XYZ(_columnPos.X + insertData.TopBottomInput.HoriPosInnerUnit, _columnPos.Y + pos, 0));

                        Dimension dim = CreateDimension(view, line, refArray, textMove);
                    }
                }
                // Y方向寸法
                {
                    double pos = 0;
                    if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    {
                        // 上面図　寸法⑥
                        // 避雷導体用電線がB面→寸法⑥はC面に作成
                        // 避雷導体用電線がないもしくはB面以外→寸法⑥はB面に作成
                        bool bC = _conductor != null && _conductorHost == COLUMN_FACE.SIDE4;
                        pos = bC ? TOP_INSERTDIMENSION_6_C_POS : TOP_INSERTDIMENSION_6_B_POS;
                    }
                    else
                    {
                        // 下面図　寸法⑧
                        // 避雷導体用電線がB面→寸法⑧はC面に作成
                        // 避雷導体用電線がないもしくはB面以外→寸法⑧はB面に作成
                        bool bC = (_conductor != null && _conductorHost == COLUMN_FACE.SIDE4);
                        pos = bC ? BOTTOM_INSERTDIMENSION_8_C_POS : BOTTOM_INSERTDIMENSION_8_B_POS;
                    }
                    //if (insertData.TopBottomInput.VerPos != 0)       // 中央なら寸法作成しない
                    {
                        ReferenceArray refArray = CreateReferenceArray(
                            new Reference[] {
                                leftBottom.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI),
                                new Reference(_horiGrid),
                                leftTop.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI)});

                        Line line = Line.CreateBound(
                            new XYZ(_columnPos.X + pos, _columnPos.Y - insertData.TopBottomInput.VerPosInnerUnit, 0),
                            new XYZ(_columnPos.X + pos, _columnPos.Y + insertData.TopBottomInput.VerPosInnerUnit, 0));

                        Dimension dim = CreateDimension(view, line, refArray);
                    }
                }

                // タグ生成
                List<FamilyInstance> insertList = new List<FamilyInstance>() { rightTop, leftTop, rightBottom, leftBottom };
                if (faceType == ATTACHEDPARTS_FACE_TYPE.TOP)
                    CreateTag(view, new Reference(GetRightTopInsert(insertList)), _columnPos + TOP_INSERTAG_POS, _columnPos + TOP_INSERTTAG_ELBOW);
                else
                    CreateTag(view, new Reference(GetLeftTopInsert(insertList)), _columnPos + BOTTOM_INSERTTAG_RECT_POS, _columnPos + BOTTOM_INSERTTAG_RECT_ELBOW);
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        FamilyInstance GetRightTopInsert(List<FamilyInstance> insertList)
        {
            double maxX = insertList.Max(x => (x.Location as LocationPoint).Point.X);
            List<FamilyInstance> rightList = insertList.FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.X, maxX));
            if (rightList.Count == 1)
                return rightList.First();

            double maxY = rightList.Max(x => (x.Location as LocationPoint).Point.Y);
            List<FamilyInstance> rightTopList = rightList.FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.Y, maxY));
            return rightTopList.First();
        }

        FamilyInstance GetLeftTopInsert(List<FamilyInstance> insertList)
        {
            double minX = insertList.Min(x => (x.Location as LocationPoint).Point.X);
            List<FamilyInstance> leftList = insertList.FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.X, minX));
            if (leftList.Count == 1)
                return leftList.First();

            double maxY = leftList.Max(x => (x.Location as LocationPoint).Point.Y);
            List<FamilyInstance> rightTopList = leftList.FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.Y, maxY));
            return rightTopList.First();
        }

        #endregion 上面図・下面図

        #region 側面

        bool CreateForSideView()
        {
            // インサート			
            if (_placedInsertList == null || _placedInsertList.Count == 0)
                return true;
            List<EditInsertViewModel> insertList = _placedInsertList.FindAll(x => x.FaceType == (int)ATTACHEDPARTS_FACE_TYPE.SIDE).ToList();

            if (insertList != null && insertList.Count != 0)
            {

                // 縦の寸法作成
                if (!CreateVerDimensionForSideView(COLUMN_FACE.SIDE1))
                    return false;
                if (!CreateVerDimensionForSideView(COLUMN_FACE.SIDE2))
                    return false;
                if (!CreateVerDimensionForSideView(COLUMN_FACE.SIDE3))
                    return false;
                if (!CreateVerDimensionForSideView(COLUMN_FACE.SIDE4))
                    return false;

                // 横の寸法作成
                foreach (EditInsertViewModel insertData in insertList)
                {
                    switch ((INSERT_SIDE_PLACE_TYPE)insertData.SidePlaceType)
                    {
                        case INSERT_SIDE_PLACE_TYPE.ONE:
                            if (!CreateHoriDimensionForSideViewOne(insertData))
                                return false;
                            break;
                        case INSERT_SIDE_PLACE_TYPE.MULTI:
                            if (!CreateHoriDimensionForSideViewMulti(insertData))
                                return false;
                            break;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// 側面　インサート縦の寸法
        /// </summary>
        /// <param name="sideType"></param>
        /// <returns></returns>
        bool CreateVerDimensionForSideView(COLUMN_FACE sideType)
        {
            try
            {
                View view = GetSideView(sideType);

                List<FamilyInstance> insertOnView = _insertList.FindAll(x => x.LookupParameter(ATTACHEDPARTS_PARAM_HOSTFACE).AsString() == PCCOLUMNPLAN_COLUMN_FACENAME[(int)sideType]);
                if (insertOnView == null || insertOnView.Count == 0)
                    return true;

                // 同じインサート単位で並べ替え
                Dictionary<string, List<FamilyInstance>> insertOnViewMap = new Dictionary<string, List<FamilyInstance>>();
                foreach (FamilyInstance insert in insertOnView)
                {
                    string key = insert.Symbol.FamilyName + ";" + insert.Symbol.Name;
                    if (!insertOnViewMap.ContainsKey(key))
                    {
                        insertOnViewMap.Add(key, new List<FamilyInstance>());
                    }
                    insertOnViewMap[key].Add(insert);
                }

                int cnt = 0;
                foreach (KeyValuePair<string, List<FamilyInstance>> item in insertOnViewMap)
                {
                    // 配置の高さ順に並び替え
                    List<FamilyInstance> insertOnViewSortByZ = item.Value.OrderBy(x => (x.Location as LocationPoint).Point.Z).ToList();

                    ReferenceArray refArray = new ReferenceArray();

                    // コンクリート下端をReferenceに追加
                    refArray.Append(_columnFaces[(int)COLUMN_FACE.BOTTOM].Reference);

                    List<double> zList = new List<double>();
                    foreach (FamilyInstance insert in insertOnViewSortByZ)
                    {
                        double zPos = (insert.Location as LocationPoint).Point.Z;
                        if (zList.FindIndex(x => Utilities.IsNearlyEqual(x, zPos)) < 0)
                        {
                            zList.Add(zPos);
                            refArray.Append(insert.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI));
                        }
                    }
                    // コンクリート上端をReferenceに追加
                    refArray.Append(_columnFaces[(int)COLUMN_FACE.TOP].Reference);

                    // 線分作成
                    double xPos = 0, yPos = 0;
                    switch (sideType)
                    {
                        case COLUMN_FACE.SIDE1:     // A面					
                            xPos = _columnPos.X - SIDE_INSERTDIMENSION_ZDIR_ABSPOS + cnt * SIDE_INSERTDIMENSION_ZDIR_INTERVAL;
                            yPos = _columnPos.Y;
                            break;
                        case COLUMN_FACE.SIDE2:     // C面
                            xPos = _columnPos.X;
                            yPos = _columnPos.Y - SIDE_INSERTDIMENSION_ZDIR_ABSPOS + cnt * SIDE_INSERTDIMENSION_ZDIR_INTERVAL;
                            break;
                        case COLUMN_FACE.SIDE3:     // D面内側
                            xPos = _columnPos.X - SIDE_INSERTDIMENSION_ZDIR_ABSPOS + cnt * SIDE_INSERTDIMENSION_ZDIR_INTERVAL;
                            yPos = _columnPos.Y;
                            break;
                        case COLUMN_FACE.SIDE4:     // B面	
                            xPos = _columnPos.X;
                            yPos = _columnPos.Y + SIDE_INSERTDIMENSION_ZDIR_ABSPOS - cnt * SIDE_INSERTDIMENSION_ZDIR_INTERVAL;
                            break;
                    }
                    Line line = Line.CreateBound(
                        new XYZ(xPos, yPos, _columnFaces[(int)COLUMN_FACE.BOTTOM].Origin.Z),
                        new XYZ(xPos, yPos, _columnFaces[(int)COLUMN_FACE.TOP].Origin.Z));
                    Dimension dim = CreateDimension(view, line, refArray);

                    cnt++;
                }

            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }

        bool CreateHoriDimensionForSideViewOne(EditInsertViewModel insertData)
        {
            if (insertData.Side1)
            {
                if (!CreateHoriDimensionForSideViewOne(insertData, COLUMN_FACE.SIDE1))
                    return false;
            }
            if (insertData.Side2)
            {
                if (!CreateHoriDimensionForSideViewOne(insertData, COLUMN_FACE.SIDE2))
                    return false;
            }
            if (insertData.Side3)
            {
                if (!CreateHoriDimensionForSideViewOne(insertData, COLUMN_FACE.SIDE3))
                    return false;
            }
            if (insertData.Side4)
            {
                if (!CreateHoriDimensionForSideViewOne(insertData, COLUMN_FACE.SIDE4))
                    return false;
            }
            return true;
        }

        bool CreateHoriDimensionForSideViewOne(EditInsertViewModel insertData, COLUMN_FACE sideType)
        {
            View view = GetSideView(sideType);

            List<FamilyInstance> list = _insertList.FindAll(x => insertData.ElementIdList.FindIndex(y => y == x.Id.IntegerValue) >= 0).ToList();
            FamilyInstance insert = list.Find(x => x.LookupParameter(ATTACHEDPARTS_PARAM_HOSTFACE).AsString() == PCCOLUMNPLAN_COLUMN_FACENAME[(int)sideType]);
            XYZ insertPos = (insert.Location as LocationPoint).Point;

            GetLeftAndRightFaceForSide(sideType, out PlanarFace faceLeft, out PlanarFace faceRight, out Grid grid);

            //if ((INSERT_SIDE_HORIZONTAL_TYPE)insertData.SideInput.HoriType == INSERT_SIDE_HORIZONTAL_TYPE.FROMCENTER)
            //{
            //	// 中央から配置→通芯からの寸法
            //	if (insertData.SideInput.HoriPos != 0)
            //	{
            //		Line line = null;
            //		switch (sideType)
            //		{
            //			case COLUMN_FACE.SIDE1: // A面
            //			case COLUMN_FACE.SIDE3: // D面内側
            //				line = Line.CreateBound(
            //					new XYZ(_columnPos.X, _columnPos.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS),
            //					new XYZ(insertPos.X, _columnPos.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS));
            //				break;
            //			case COLUMN_FACE.SIDE2:
            //			case COLUMN_FACE.SIDE4:
            //				line = Line.CreateBound(
            //					new XYZ(_columnPos.X, _columnPos.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS),
            //					new XYZ(_columnPos.X, insertPos.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS));
            //				break;
            //		}

            //		ReferenceArray refArray = CreateReferenceArray(new Reference[]
            //		{
            //			new Reference(grid),
            //			insert.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER)
            //		});

            //		Dimension dim = CreateDimension(view, line, refArray);

            //		// タグ生成
            //		bool bLeft = insertData.SideInput.HoriPos < 0;
            //		CreateSideInsertTag(view, sideType, insert, bLeft);
            //	}
            //}
            //else
            {
                // 左右から配置→柱面からの寸法
                Line line = null;
                switch (sideType)
                {
                    case COLUMN_FACE.SIDE1: // A面
                    case COLUMN_FACE.SIDE3: // D面内側
                        line = Line.CreateBound(
                        new XYZ(faceLeft.Origin.X, _columnPos.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS),
                        new XYZ(faceRight.Origin.X, _columnPos.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS));
                        break;
                    case COLUMN_FACE.SIDE2:
                    case COLUMN_FACE.SIDE4:
                        line = Line.CreateBound(
                        new XYZ(_columnPos.X, faceLeft.Origin.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS),
                        new XYZ(_columnPos.X, faceRight.Origin.Y, insertPos.Z + SIDE_INSERTDIMENSION_HORI_POS));
                        break;
                }

                ReferenceArray refArray = CreateReferenceArray(new Reference[]
                {
                    faceLeft.Reference,
                    insert.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER),
                    faceRight.Reference
                });

                Dimension dim = CreateDimension(view, line, refArray);

                // タグ生成
                bool bLeft = (INSERT_SIDE_HORIZONTAL_TYPE)insertData.SideInput.HoriType == INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT;
                CreateSideInsertTag(view, sideType, insert, bLeft);

            }
            return true;
        }

        bool CreateHoriDimensionForSideViewMulti(EditInsertViewModel insertData)
        {
            if (insertData.Side1)
            {
                if (!CreateHoriDimensionForSideViewMulti(insertData, COLUMN_FACE.SIDE1))
                    return false;
            }
            if (insertData.Side2)
            {
                if (!CreateHoriDimensionForSideViewMulti(insertData, COLUMN_FACE.SIDE2))
                    return false;
            }
            if (insertData.Side3)
            {
                if (!CreateHoriDimensionForSideViewMulti(insertData, COLUMN_FACE.SIDE3))
                    return false;
            }
            if (insertData.Side4)
            {
                if (!CreateHoriDimensionForSideViewMulti(insertData, COLUMN_FACE.SIDE4))
                    return false;
            }

            return true;
        }

        bool CreateHoriDimensionForSideViewMulti(EditInsertViewModel insertData, COLUMN_FACE sideType)
        {
            View view = GetSideView(sideType);

            List<FamilyInstance> listAll = _insertList.FindAll(x => insertData.ElementIdList.FindIndex(y => y == x.Id.IntegerValue) >= 0).ToList();
            List<FamilyInstance> listOnSide = listAll.FindAll(x => x.LookupParameter(ATTACHEDPARTS_PARAM_HOSTFACE).AsString() == PCCOLUMNPLAN_COLUMN_FACENAME[(int)sideType]).ToList();

            // 一番下の段のインサートに絞り込み
            double min = listOnSide.Min(x => (x.Location as LocationPoint).Point.Z);
            List<FamilyInstance> bottomRowList = listOnSide.FindAll(x => Utilities.IsNearlyEqual(min, (x.Location as LocationPoint).Point.Z)).ToList();

            GetLeftAndRightFaceForSide(sideType, out PlanarFace faceLeft, out PlanarFace faceRight, out Grid grid);

            // 左右から配置→柱面からの寸法
            Line line = null;
            switch (sideType)
            {
                case COLUMN_FACE.SIDE1: // A面
                case COLUMN_FACE.SIDE3: // D面内側

                    // X値でソート
                    bottomRowList = bottomRowList.OrderBy(x => (x.Location as LocationPoint).Point.X).ToList();
                    line = Line.CreateBound(
                    new XYZ(faceLeft.Origin.X, _columnPos.Y, min + SIDE_INSERTDIMENSION_HORI_POS),
                    new XYZ(faceRight.Origin.X, _columnPos.Y, min + SIDE_INSERTDIMENSION_HORI_POS));
                    break;
                case COLUMN_FACE.SIDE2:
                case COLUMN_FACE.SIDE4:

                    // Y値でソート
                    bottomRowList = bottomRowList.OrderBy(x => (x.Location as LocationPoint).Point.Y).ToList();
                    line = Line.CreateBound(
                    new XYZ(_columnPos.X, faceLeft.Origin.Y, min + SIDE_INSERTDIMENSION_HORI_POS),
                    new XYZ(_columnPos.X, faceRight.Origin.Y, min + SIDE_INSERTDIMENSION_HORI_POS));
                    break;
            }
            ReferenceArray refArray = new ReferenceArray();
            refArray.Append(faceLeft.Reference);

            foreach (FamilyInstance insert in bottomRowList)
            {
                refArray.Append(insert.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER));
            }

            refArray.Append(faceRight.Reference);

            Dimension dim = CreateDimension(view, line, refArray);

            // タグ生成
            // 基準が左から・中央から且つ位置が左の場合は柱の左側に作成
            bool bTagLeft =
                (INSERT_SIDE_HORIZONTAL_TYPE)insertData.SideInput.HoriType == INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT ||
                ((INSERT_SIDE_HORIZONTAL_TYPE)insertData.SideInput.HoriType == INSERT_SIDE_HORIZONTAL_TYPE.FROMCENTER && insertData.SideInput.HoriPos < 0);

            // 一番上の段の左右端に対してタグ生成
            // 一番下の段のインサートに絞り込み
            double max = listAll.Max(x => (x.Location as LocationPoint).Point.Z);
            List<FamilyInstance> topRowList = listOnSide.FindAll(x => Utilities.IsNearlyEqual(max, (x.Location as LocationPoint).Point.Z)).ToList();
            IndependentTag tag = CreateSideInsertTag(view, sideType, topRowList, bTagLeft);
            return true;
        }

        void GetLeftAndRightFaceForSide(COLUMN_FACE sideType, out PlanarFace faceLeft, out PlanarFace faceRight, out Grid grid)
        {
            grid = null;
            faceLeft = null;
            faceRight = null;
            switch (sideType)
            {
                case COLUMN_FACE.SIDE1: // A面
                case COLUMN_FACE.SIDE3: // D面内側
                    grid = _verGrid;
                    faceLeft = _columnFaces[(int)COLUMN_FACE.SIDE4];        // 左側の面→B面
                    faceRight = _columnFaces[(int)COLUMN_FACE.SIDE2];       // 右側の面→C面
                    break;
                case COLUMN_FACE.SIDE2: // C面
                    grid = _horiGrid;
                    faceLeft = _columnFaces[(int)COLUMN_FACE.SIDE1];        // 左側の面→A面
                    faceRight = _columnFaces[(int)COLUMN_FACE.SIDE3];       // 右側の面→D面
                    break;
                case COLUMN_FACE.SIDE4: // B面
                    grid = _horiGrid;
                    faceLeft = _columnFaces[(int)COLUMN_FACE.SIDE3];        // 左側の面→D面
                    faceRight = _columnFaces[(int)COLUMN_FACE.SIDE1];       // 右側の面→A面
                    break;
            }
        }


        /// <summary>
        /// 避雷導体用電線タグ
        /// </summary>
        /// <returns></returns>
        bool CreateConductorTag()
        {
            View view = GetSideView(_conductorHost);
            try
            {
                // タグシンボル取得
                FamilySymbol tagLengthTop = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_ElectricalEquipmentTags, CONDUCTOR_LENGTHTAG_FAMILYNAME, CONDUCTOR_LENGTHTAG_TOP_TYPENAME);
                FamilySymbol tagLengthBottom = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_ElectricalEquipmentTags, CONDUCTOR_LENGTHTAG_FAMILYNAME, CONDUCTOR_LENGTHTAG_BOTTOM_TYPENAME);
                FamilySymbol tagVoid = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_ElectricalEquipmentTags, CONDUCTOR_VOID_TYPENAME);

                Reference reference = new Reference(_conductor);

                XYZ conductorPos = (_conductor.Location as LocationPoint).Point;

                // 先付部品タグ位置
                XYZ attachTagPos = null;
                XYZ attachTagElbow = null;
                XYZ attachTagLeader = null;

                // 天端付けタグ位置
                XYZ topTagPos = null;
                XYZ topTagElbow = null;
                XYZ topTagLeader = null;

                // 下端付けタグ位置
                XYZ bottomTagPos = null;
                XYZ bottomTagElbow = null;
                XYZ bottomTagLeader = null;

                // 欠け込みタグ位置
                XYZ voidTagPos = null;
                XYZ voidTagElbow = null;
                XYZ voidTagLeader = null;


                double columnTopZ = _columnFaces[(int)COLUMN_FACE.TOP].Origin.Z;
                double columnBottomZ = _columnFaces[(int)COLUMN_FACE.BOTTOM].Origin.Z;

                attachTagLeader = new XYZ(conductorPos.X, conductorPos.Y, columnTopZ + CONDUCTOR_ATTACHEDTAG_LEADER_VERPOS_FROMCOLUMNTOP);
                topTagLeader = new XYZ(conductorPos.X, conductorPos.Y, columnTopZ + CONDUCTOR_TOPTAG_LEADER_VERPOS_FROMCOLUMNTOP);
                bottomTagLeader = new XYZ(conductorPos.X, conductorPos.Y, columnBottomZ + CONDUCTOR_BOTTOMTAG_LEADER_VERPOS_FROMCOLUMNBOTTOM);
                voidTagLeader = new XYZ(conductorPos.X, conductorPos.Y, columnBottomZ + CONDUCTOR_VOIDTAG_LEADER_VERPOS_FROMCOLUMNBOTTOM);

                switch (_conductorHost)
                {
                    case COLUMN_FACE.SIDE1: // A面
                    case COLUMN_FACE.SIDE3: // D面内側
                        attachTagPos = new XYZ(_columnPos.X + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER, _columnPos.Y, columnTopZ + CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP);
                        attachTagElbow = new XYZ(_columnPos.X + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH, _columnPos.Y, columnTopZ + CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP);

                        topTagPos = new XYZ(_columnPos.X + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER, _columnPos.Y, columnTopZ + CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP);
                        topTagElbow = new XYZ(_columnPos.X + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH, _columnPos.Y, columnTopZ + CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP);

                        bottomTagPos = new XYZ(_columnPos.X - CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER, _columnPos.Y, columnBottomZ + CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM);
                        bottomTagElbow = new XYZ(_columnPos.X - CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER + CONDUCTOR_BOTTOMTAG_ELBOWLENGTH, _columnPos.Y, columnBottomZ + CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM);

                        voidTagPos = new XYZ(_columnPos.X - CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER, _columnPos.Y, columnBottomZ + CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM);
                        voidTagElbow = new XYZ(_columnPos.X - CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER + CONDUCTOR_VOIDTAG_ELBOWLENGTH, _columnPos.Y, columnBottomZ + CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM);
                        break;
                    case COLUMN_FACE.SIDE2: // C面
                        attachTagPos = new XYZ(_columnPos.X, _columnPos.Y + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER, columnTopZ + CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP);
                        attachTagElbow = new XYZ(_columnPos.X, _columnPos.Y + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH, columnTopZ + CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP);

                        topTagPos = new XYZ(_columnPos.X, _columnPos.Y + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER, columnTopZ + CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP);
                        topTagElbow = new XYZ(_columnPos.X, _columnPos.Y + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH, columnTopZ + CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP);

                        bottomTagPos = new XYZ(_columnPos.X, _columnPos.Y - CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER, columnBottomZ + CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM);
                        bottomTagElbow = new XYZ(_columnPos.X, _columnPos.Y - CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER + CONDUCTOR_BOTTOMTAG_ELBOWLENGTH, columnBottomZ + CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM);

                        voidTagPos = new XYZ(_columnPos.X, _columnPos.Y - CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER, columnBottomZ + CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM);
                        voidTagElbow = new XYZ(_columnPos.X, _columnPos.Y - CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER + CONDUCTOR_VOIDTAG_ELBOWLENGTH, columnBottomZ + CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM);
                        break;
                    case COLUMN_FACE.SIDE4: // B面
                        attachTagPos = new XYZ(_columnPos.X, _columnPos.Y + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER, columnTopZ + CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP);
                        attachTagElbow = new XYZ(_columnPos.X, _columnPos.Y + ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH, columnTopZ + CONDUCTOR_ATTACHEDTAG_VERPOS_FROMCCOLUMNTOP);

                        topTagPos = new XYZ(_columnPos.X, _columnPos.Y - ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER, columnTopZ + CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP);
                        topTagElbow = new XYZ(_columnPos.X, _columnPos.Y - ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER + ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH, columnTopZ + CONDUCTOR_TOPTAG_VERPOS_FROMCOLUMNTOP);

                        bottomTagPos = new XYZ(_columnPos.X, _columnPos.Y + CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER, columnBottomZ + CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM);
                        bottomTagElbow = new XYZ(_columnPos.X, _columnPos.Y + CONDUCTOR_BOTTOMTAG_HORIPOS_FROMCOLUMNCENTER - CONDUCTOR_BOTTOMTAG_ELBOWLENGTH, columnBottomZ + CONDUCTOR_BOTTOMTAG_VERPOS_FROMCOLUMNBOTTOM);

                        voidTagPos = new XYZ(_columnPos.X, _columnPos.Y + CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER, columnBottomZ + CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM);
                        voidTagElbow = new XYZ(_columnPos.X, _columnPos.Y + CONDUCTOR_VOIDTAG_HORIPOS_FROMCOLUMNCENTER - CONDUCTOR_VOIDTAG_ELBOWLENGTH, columnBottomZ + CONDUCTOR_VOIDTAG_VERPOS_FROMCOLUMNBOTTOM);
                        break;
                }


                // 先付部品タグ作成
                CreateTag(view, reference, attachTagPos, attachTagElbow, null, attachTagLeader);


                // 天端付けタグ作成
                CreateTag(view, reference, topTagPos, topTagElbow, tagLengthTop, topTagLeader);

                // 下端付けタグ作成
                CreateTag(view, reference, bottomTagPos, bottomTagElbow, tagLengthBottom, bottomTagLeader);

                // 欠け込みタグ作成
                CreateTag(view, reference, voidTagPos, voidTagElbow, tagVoid, voidTagLeader);



            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 避雷導体用電線寸法
        /// </summary>
        /// <returns></returns>
        bool UpdateConductorDimension()
        {
            try
            {
                Line line1 = null;
                Line line2 = null;
                ReferenceArray refArray1 = null;
                ReferenceArray refArray2 = null;
                double tmp;

                GetLeftAndRightFaceForSide(_conductorHost, out PlanarFace faceLeft, out PlanarFace faceRight, out Grid grid);

                switch (_conductorHost)
                {
                    case COLUMN_FACE.SIDE1: // A面
                    case COLUMN_FACE.SIDE3: // D面内側
                        tmp = _conductorHost == COLUMN_FACE.SIDE3 ?
                              _placedCondutorData.VerPosInnerUnit + _placedCondutorData.ConductorLength - CONDUCTOR_DIMENSION_D_OFFSET :
                              _placedCondutorData.VerPosInnerUnit - _placedCondutorData.ConductorLength - CONDUCTOR_DIMENSION_A_OFFSET;

                        line1 = Line.CreateBound(
                        new XYZ(_placedCondutorData.HoriPosInnerUnit, tmp, 0), new XYZ(0, tmp, 0));

                        refArray1 = CreateReferenceArray(new Reference[]
                        {
                        new Reference(_verGrid),
                        _conductorFamily.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI)
                        });

                        line2 = Line.CreateBound(
                            new XYZ(Math.Abs(faceRight.Origin.X), 0, 0),
                            new XYZ(Math.Abs(faceRight.Origin.X), _placedCondutorData.VerPosInnerUnit, 0));

                        refArray2 = CreateReferenceArray(new Reference[]
                        {
                        new Reference(_horiGrid),
                        _conductorFamily.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER)
                        });

                        break;
                    case COLUMN_FACE.SIDE2: // C面
                    case COLUMN_FACE.SIDE4: // B面
                        tmp = _conductorHost == COLUMN_FACE.SIDE2 ? CONDUCTOR_DIMENSION_C_OFFSET :
                            _columnPos.X + _placedCondutorData.HoriPosInnerUnit - _placedCondutorData.ConductorLength - CONDUCTOR_DIMENSION_B_OFFSET;

                        line1 = Line.CreateBound(
                        new XYZ(tmp, _placedCondutorData.VerPosInnerUnit, 0), new XYZ(tmp, 0, 0));

                        refArray1 = CreateReferenceArray(new Reference[]
                        {
                        new Reference(_horiGrid),
                        _conductorFamily.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI)
                        });

                        tmp = _conductorHost == COLUMN_FACE.SIDE2 ? faceRight.Origin.Y : faceLeft.Origin.Y;
                        tmp = Math.Abs(tmp) + CONDUCTOR_DIMENSION_D_OFFSET;
                        line2 = Line.CreateBound(
                            new XYZ(0, tmp, 0),
                            new XYZ(_placedCondutorData.HoriPosInnerUnit, tmp, 0));

                        refArray2 = CreateReferenceArray(new Reference[]
                        {
                        new Reference(_verGrid),
                        _conductorFamily.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER)
                        });
                        break;
                }

                // 上面図
                CreateDimension(_viewTop, line1, refArray1);
                CreateDimension(_viewTop, line2, refArray2);

                // 下面図
                CreateDimension(_viewBottom, line1, refArray1);
                CreateDimension(_viewBottom, line2, refArray2);
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }
        #endregion


        #region  コーナーガードタグ更新
        bool UpdateCornerguard()
        {
            if (!UpdateCornerguard(COLUMN_FACE.SIDE1, _cornerAb, _cornerAc))
                return false;

            if (!UpdateCornerguard(COLUMN_FACE.SIDE2, _cornerAc, _cornerCd))
                return false;

            if (!UpdateCornerguard(COLUMN_FACE.SIDE3, _cornerBd, _cornerCd))
                return false;

            if (!UpdateCornerguard(COLUMN_FACE.SIDE4, _cornerBd, _cornerAb))
                return false;

            return true;
        }

        bool UpdateCornerguard(COLUMN_FACE sideType, FamilyInstance cornerLeft, FamilyInstance cornerRight)
        {
            if ((cornerLeft == null || !cornerLeft.IsValidObject) &&
                (cornerRight == null || !cornerRight.IsValidObject))
                return true;

            try
            {
                View view = GetSideView(sideType);

                // 該当ビューの寸法・タグ取得
                List<Dimension> dimensionList = Utilities.GetDimensionListOnView(_doc, view);
                List<IndependentTag> tagList = Utilities.GetIndependentTagListOnView(_doc, view, BuiltInCategory.OST_GenericModelTags);


                GetLeftAndRightFaceForSide(sideType, out PlanarFace faceLeft, out PlanarFace faceRight, out Grid grid);

                if (cornerLeft != null && cornerLeft.IsValidObject)
                {
                    // 寸法取得
                    Dimension dim = dimensionList.Find(x => IncludeReference(x.References, cornerLeft));

                    // タグのヘッドとエルボ位置
                    XYZ tagHeadePos = null, tagElbowPos = null;

                    // 寸法移動
                    switch (sideType)
                    {
                        case COLUMN_FACE.SIDE1: // A面
                        case COLUMN_FACE.SIDE3: // D面
                            {
                                double xPos = (dim.Curve as Line).Origin.X;
                                ElementTransformUtils.MoveElement(_doc, dim.Id, new XYZ(-xPos + _columnPos.X - CORNERGUARDDIMENSIONLEFT_HORIPOS_FROMCLUMNCENTER, 0, 0));

                                tagHeadePos = new XYZ(
                                    _columnPos.X - CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER,
                                    0,
                                    _columnPos.Z + CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM);

                                tagElbowPos = new XYZ(
                                    _columnPos.X - CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER,
                                    0,
                                    _columnPos.Z + CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM);
                            }
                            break;
                        case COLUMN_FACE.SIDE2: // C面
                            {
                                double yPos = (dim.Curve as Line).Origin.Y;
                                ElementTransformUtils.MoveElement(_doc, dim.Id, new XYZ(0, -yPos + _columnPos.Y - CORNERGUARDDIMENSIONLEFT_HORIPOS_FROMCLUMNCENTER, 0));

                                tagHeadePos = new XYZ(
                                    0,
                                    _columnPos.Y - CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM);

                                tagElbowPos = new XYZ(
                                    0,
                                    _columnPos.Y - CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM);
                            }
                            break;
                        case COLUMN_FACE.SIDE4: // B面
                            {
                                double yPos = (dim.Curve as Line).Origin.Y;
                                ElementTransformUtils.MoveElement(_doc, dim.Id, new XYZ(0, -yPos + _columnPos.Y + CORNERGUARDDIMENSIONLEFT_HORIPOS_FROMCLUMNCENTER, 0));

                                tagHeadePos = new XYZ(
                                    0,
                                    _columnPos.Y + CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM);

                                tagElbowPos = new XYZ(
                                    0,
                                    _columnPos.Y + CORNERGUARDTAGHEADLEFT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM);
                            }
                            break;
                    }

                    // タグ取得
                    IndependentTag tag = tagList.Find(x => x.TaggedLocalElementId.IntegerValue == cornerLeft.Id.IntegerValue);
                    BoundingBoxXYZ box = cornerLeft.get_BoundingBox(view);
                    // タグ先端移動
                    XYZ leaderPos = new XYZ(faceLeft.Origin.X, faceLeft.Origin.Y, (box.Min.Z + box.Max.Z) / 2);
                    tag.LeaderEnd = leaderPos;

                    tag.TagHeadPosition = tagHeadePos;
                    tag.LeaderElbow = tagElbowPos;
                }

                if (cornerRight != null && cornerRight.IsValidObject)
                {
                    // 寸法移動
                    Dimension dim = dimensionList.Find(x => IncludeReference(x.References, cornerRight));

                    // タグのヘッドとエルボ位置
                    XYZ tagHeadePos = null, tagElbowPos = null;

                    switch (sideType)
                    {
                        case COLUMN_FACE.SIDE1:
                        case COLUMN_FACE.SIDE3:
                            {
                                double xPos = (dim.Curve as Line).Origin.X;
                                ElementTransformUtils.MoveElement(_doc, dim.Id, new XYZ(-xPos + _columnPos.X + CORNERGUARDDIMENSIONRIGHT_HORIPOS_FROMCLUMNCENTER, 0, 0));

                                tagHeadePos = new XYZ(
                                    _columnPos.X + CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER,
                                    0,
                                    _columnPos.Z + CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM);

                                tagElbowPos = new XYZ(
                                    _columnPos.X + CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER,
                                    0,
                                    _columnPos.Z + CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM);
                            }
                            break;
                        case COLUMN_FACE.SIDE2:
                            {
                                double yPos = (dim.Curve as Line).Origin.Y;
                                ElementTransformUtils.MoveElement(_doc, dim.Id, new XYZ(0, -yPos + _columnPos.Y + CORNERGUARDDIMENSIONRIGHT_HORIPOS_FROMCLUMNCENTER, 0));

                                tagHeadePos = new XYZ(
                                    0,
                                    _columnPos.Y + CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM);

                                tagElbowPos = new XYZ(
                                    0,
                                    _columnPos.Y + CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM);
                            }
                            break;
                        case COLUMN_FACE.SIDE4:
                            {
                                double yPos = (dim.Curve as Line).Origin.Y;
                                ElementTransformUtils.MoveElement(_doc, dim.Id, new XYZ(0, -yPos + _columnPos.Y - CORNERGUARDDIMENSIONRIGHT_HORIPOS_FROMCLUMNCENTER, 0));

                                tagHeadePos = new XYZ(
                                    0,
                                    _columnPos.Y - CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGHEAD_VERPOS_FROMCLUMNBOTTOM);

                                tagElbowPos = new XYZ(
                                    0,
                                    _columnPos.Y - CORNERGUARDTAGHEADRIGHT_HORIPOS_FROMCLUMNCENTER,
                                    _columnPos.Z + CORNERGUARDTAGELBOW_VERPOS_FROMCLUMNBOTTOM);
                            }
                            break;
                    }
                    // タグ取得
                    IndependentTag tag = tagList.Find(x => x.TaggedLocalElementId.IntegerValue == cornerRight.Id.IntegerValue);
                    BoundingBoxXYZ box = cornerRight.get_BoundingBox(view);
                    // タグ先端移動
                    XYZ leaderPos = new XYZ(faceRight.Origin.X, faceRight.Origin.Y, (box.Min.Z + box.Max.Z) / 2);
                    tag.LeaderEnd = leaderPos;

                    tag.TagHeadPosition = tagHeadePos;
                    tag.LeaderElbow = tagElbowPos;
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }

        bool IncludeReference(ReferenceArray array, Element elem)
        {
            foreach (Reference reference in array)
            {
                if (reference.ElementId.IntegerValue == elem.Id.IntegerValue)
                    return true;
            }
            return false;
        }

        #endregion

        #region 帯筋寸法

        bool UpdateHoopDimension()
        {
            // 柱頭部断面図
            if (!UpdateHoopDimension(_viewTopSection))
                return false;

            // 中間部断面図
            if (!UpdateHoopDimension(_viewMiddleSection))
                return false;

            return true;
        }

        bool UpdateHoopDimension(View view)
        {
            // ビューに表示中の帯筋取得
            //260219修正
            //FamilyInstance hoop = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_PipeAccessory, PCCOLUMNPLAN_HOOP_FAMILYNAME)
            //    .FindAll(x => Utilities.IsElementVisibleInView(view, x) && x.SuperComponent != null && x.SuperComponent.Name == PCCOLUMNPLAN_HOOP_MAINREBARSET_TYPENAME)
            //    .First();

            FamilyInstance hoop = null;
            List<FamilyInstance> hoopList = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_PipeAccessory, PCCOLUMNPLAN_HOOP_FAMILYNAME);
            List<FamilyInstance> hoopMainList = hoopList.FindAll(x => Utilities.IsElementVisibleInView(view, x) && x.SuperComponent != null && x.SuperComponent.Name == PCCOLUMNPLAN_HOOP_MAINREBARSET_TYPENAME);
            if (hoopMainList != null && hoopMainList.Count > 0) {
                hoop = hoopMainList.First();
            }
            else {
                return true;
            }

            // 寸法⑤
            {
                Line line = Line.CreateBound(
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, _columnPos.Y + HOOPDIMENSION_VERPOS_FROMCOLUMNCENTER, view.Origin.Z),
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, _columnPos.Y + HOOPDIMENSION_VERPOS_FROMCOLUMNCENTER, view.Origin.Z));

                ReferenceArray refArray = new ReferenceArray();
                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE4].Reference);

                refArray.Append(Utilities.GetReferenceByName(hoop, HOOP_REFERENCENAME_XMINUS));
                refArray.Append(Utilities.GetReferenceByName(hoop, HOOP_REFERENCENAME_XPLUS));

                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE2].Reference);

                CreateDimension(view, line, refArray);
            }

            // 寸法⑥
            {
                Line line = Line.CreateBound(
                    new XYZ(_columnPos.X - HOOPDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE1].Origin.Y, view.Origin.Z),
                    new XYZ(_columnPos.X - HOOPDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE3].Origin.Y, view.Origin.Z));

                ReferenceArray refArray = new ReferenceArray();
                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE1].Reference);

                refArray.Append(Utilities.GetReferenceByName(hoop, HOOP_REFERENCENAME_YMINUS));
                refArray.Append(Utilities.GetReferenceByName(hoop, HOOP_REFERENCENAME_YPLUS));

                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE3].Reference);

                CreateDimension(view, line, refArray);
            }

            //260202部材図
            List<FamilyInstance> instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_JOINT_TYPENAME);
            if (instances.Count > 0)
                view.HideElements(instances.Select(i => i.Id).ToArray());

            return true;
        }
        #endregion

        #region 主筋寸法更新

        bool UpdateMainRebarDimension(PcColumnPlanColumnModel columnLeader)
        {
            if (!UpdateMainRebarDimensionForBtmView(_viewBottom))
                return false;

            if (!UpdateMainRebarDimension(_viewTopSection))
                return false;

            if (!UpdateMainRebarDimension(_viewMiddleSection))
                return false;

            return true;
        }

        bool UpdateMainRebarDimensionForBtmView(View view)
        {
            // 柱頭部断面図で表示中の主筋単管取得
            List<FamilyInstance> mainRebarList = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_MAINREBAR_FAMILYNAME)
                .FindAll(x => Utilities.IsElementVisibleInView(view, x));
            if (mainRebarList.Count == 0)
                mainRebarList = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_MAINREBAR_FAMILYNAME);

            {
                // Y1段筋の主筋取得
                double minY = mainRebarList.Min(x => (x.Location as LocationPoint).Point.Y);
                List<FamilyInstance> mainRebarY1List = mainRebarList
                    .FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.Y, minY))
                    .OrderBy(y => (y.Location as LocationPoint).Point.X).ToList();

                Line line = Line.CreateBound(
                        new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, minY - MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE_FORBOTTOMVIEW, _viewSleeve.Origin.Z),
                        new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, minY - MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE_FORBOTTOMVIEW, _viewSleeve.Origin.Z));

                ReferenceArray refArray = new ReferenceArray();

                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE4].Reference);
                foreach (FamilyInstance mainRebar in mainRebarY1List)
                {
                    refArray.Append(mainRebar.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER));
                }
                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE2].Reference);

                // 寸法作成
                if (!CreateMainRebarDimension(view, line, refArray, new XYZ(0, SLEEVEDIMENSION_TEXT_MOVE, 0), XYZ.BasisX))
                    return false;
            }

            {
                // X1段筋の主筋取得
                double maxX = mainRebarList.Max(x => (x.Location as LocationPoint).Point.X);
                List<FamilyInstance> mainRebarX1List = mainRebarList
                    .FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.X, maxX))
                    .OrderBy(y => (y.Location as LocationPoint).Point.X).ToList();

                Line line = Line.CreateBound(
                    new XYZ(maxX + MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE_FORBOTTOMVIEW, _columnFaces[(int)COLUMN_FACE.SIDE1].Origin.Y, _viewSleeve.Origin.Z),
                    new XYZ(maxX + MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE_FORBOTTOMVIEW, _columnFaces[(int)COLUMN_FACE.SIDE3].Origin.Y, _viewSleeve.Origin.Z));

                ReferenceArray refArray = new ReferenceArray();

                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE1].Reference);
                foreach (FamilyInstance mainRebar in mainRebarX1List)
                {
                    refArray.Append(mainRebar.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI));
                }
                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE3].Reference);

                // 寸法作成
                if (!CreateMainRebarDimension(view, line, refArray, new XYZ(MAINREBARDIMENSION_TEXT_MOVE, 0, 0), XYZ.BasisY))
                    return false;
            }

            //  
            return true;
        }

        bool UpdateMainRebarDimension(View view)
        {
            // 柱頭部断面図で表示中の主筋単管取得
            List<FamilyInstance> mainRebarList =
                Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_MAINREBAR_FAMILYNAME)
                .FindAll(x => Utilities.IsElementVisibleInView(view, x));

            {
                // Y1段筋の主筋取得
                double minY = mainRebarList.Min(x => (x.Location as LocationPoint).Point.Y);
                List<FamilyInstance> mainRebarY1List = mainRebarList
                    .FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.Y, minY))
                    .OrderBy(y => (y.Location as LocationPoint).Point.X).ToList();

                Line line = Line.CreateBound(
                        new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, minY - MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE, _viewSleeve.Origin.Z),
                        new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, minY - MAINREBARDIMENSION_VERPOS_FROMCOLUMNFACE, _viewSleeve.Origin.Z));

                ReferenceArray refArray = new ReferenceArray();

                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE4].Reference);
                foreach (FamilyInstance mainRebar in mainRebarY1List)
                {
                    refArray.Append(mainRebar.GetReferenceByName(INSERT_REFERENCENAME_CENTER_VER));
                }
                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE2].Reference);

                // 寸法作成
                if (!CreateMainRebarDimension(view, line, refArray, new XYZ(0, -SLEEVEDIMENSION_TEXT_MOVE, 0), XYZ.BasisX))
                    return false;
            }

            {
                // X1段筋の主筋取得
                double maxX = mainRebarList.Max(x => (x.Location as LocationPoint).Point.X);
                List<FamilyInstance> mainRebarX1List = mainRebarList
                    .FindAll(x => Utilities.IsNearlyEqual((x.Location as LocationPoint).Point.X, maxX))
                    .OrderBy(y => (y.Location as LocationPoint).Point.X).ToList();

                Line line = Line.CreateBound(
                    new XYZ(maxX + MAINREBARDIMENSION_HORIPOS_FROMCOLUMNFACE, _columnFaces[(int)COLUMN_FACE.SIDE1].Origin.Y, _viewSleeve.Origin.Z),
                    new XYZ(maxX + MAINREBARDIMENSION_HORIPOS_FROMCOLUMNFACE, _columnFaces[(int)COLUMN_FACE.SIDE3].Origin.Y, _viewSleeve.Origin.Z));

                ReferenceArray refArray = new ReferenceArray();

                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE1].Reference);
                foreach (FamilyInstance mainRebar in mainRebarX1List)
                {
                    refArray.Append(mainRebar.GetReferenceByName(INSERT_REFERENCENAME_CENTER_HORI));
                }
                refArray.Append(_columnFaces[(int)COLUMN_FACE.SIDE3].Reference);

                // 寸法作成
                if (!CreateMainRebarDimension(view, line, refArray, new XYZ(MAINREBARDIMENSION_TEXT_MOVE, 0, 0), XYZ.BasisY))
                    return false;
            }


            return true;
        }

        bool CreateMainRebarDimension(View view, Line line, ReferenceArray refArray, XYZ textMove, XYZ textAdjustDir)
        {
            try
            {
                Dimension dim = CreateDimension(view, line, refArray);
                int segmentSize = dim.Segments.Size;
                if (segmentSize >= 4)
                {
                    dim.Segments.get_Item(1).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 2).TextPosition += textMove;
                }
                if (segmentSize >= 8)
                {
                    dim.Segments.get_Item(3).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 4).TextPosition += textMove;

                }
                if (segmentSize >= 12)
                {
                    dim.Segments.get_Item(5).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 6).TextPosition += textMove;
                }
                if (segmentSize % 4 == 3)
                    dim.Segments.get_Item((segmentSize + 1) / 2 - 1).TextPosition += textMove;

                // 上段と下段でそれぞれ調整
                /*if (segmentSize >= 8)
                {
                    // 上段の1つめ
                    dim.Segments.get_Item(0).TextPosition -= textAdjustDir * MAINREBARDIMENSION_TEXT_1ST_ADJUST;
                    dim.Segments.get_Item(segmentSize - 1).TextPosition += textAdjustDir * MAINREBARDIMENSION_TEXT_1ST_ADJUST;

                    // 下段の1つめ
                    dim.Segments.get_Item(1).TextPosition -= textAdjustDir * MAINREBARDIMENSION_TEXT_1ST_ADJUST;
                    dim.Segments.get_Item(segmentSize - 2).TextPosition += textAdjustDir * MAINREBARDIMENSION_TEXT_1ST_ADJUST;
                }
                if (segmentSize >= 10)
                {
                    // 上段の2つめ
                    dim.Segments.get_Item(2).TextPosition -= textAdjustDir * MAINREBARDIMENSION_TEXT_2ND_ADJUST;
                    dim.Segments.get_Item(segmentSize - 3).TextPosition += textAdjustDir * MAINREBARDIMENSION_TEXT_2ND_ADJUST;
                }
                if (segmentSize >= 12)
                {
                    // 下段の2つめ
                    dim.Segments.get_Item(3).TextPosition -= textAdjustDir * MAINREBARDIMENSION_TEXT_2ND_ADJUST;
                    dim.Segments.get_Item(segmentSize - 4).TextPosition += textAdjustDir * MAINREBARDIMENSION_TEXT_2ND_ADJUST;
                }
                if (segmentSize >= 10)
                {
                    // 中央
                    int center = segmentSize / 2 - 1;
                    dim.Segments.get_Item(center).TextPosition -= textAdjustDir * MAINREBARDIMENSION_TEXT_CENTER_ADJUST;
                    dim.Segments.get_Item(segmentSize - center - 1).TextPosition += textAdjustDir * MAINREBARDIMENSION_TEXT_CENTER_ADJUST;
                }*/
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;


        }


        #endregion


        #region 継手寸法更新

        /// <summary>
        /// スリーブ部断面図の寸法⑦⑧更新
        /// </summary>
        /// <returns></returns>
        bool UpdateSleeveDimension(PcColumnPlanColumnModel columnLeader)
        {
            // 寸法⑦
            {
                Line line = Line.CreateBound(
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, _columnPos.Y - SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER, _viewSleeve.Origin.Z),
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, _columnPos.Y - SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER, _viewSleeve.Origin.Z));

                ReferenceArray refArray = CreateReferenceArrayForSleeveDimension(
                    COLUMN_FACE.SIDE4,
                    COLUMN_FACE.SIDE2,
                    JOINT_REFERENCENAME_XLEFT,
                    JOINT_REFERENCENAME_XRIGHT,
                    JOINT_REFERENCENAME_CENTER_VER,
                    columnLeader.Y1BottomRebar,
                    columnLeader.Y2BottomRebar,
                    columnLeader.IsVinylDirectionTopAndBottomPcColumnPlan,
                    columnLeader.Is22VinylDirectionInside);

                if (!CreateSleeveDimension(
                    _viewSleeve,
                    line,
                    refArray,
                    new XYZ(0, SLEEVEDIMENSION_TEXT_MOVE, 0),
                    XYZ.BasisX))
                    return false;
            }
            // 寸法⑧
            {
                Line line = Line.CreateBound(
                    new XYZ(_columnPos.X + SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE1].Origin.Y, _viewSleeve.Origin.Z),
                    new XYZ(_columnPos.X + SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE3].Origin.Y, _viewSleeve.Origin.Z));

                ReferenceArray refArray = CreateReferenceArrayForSleeveDimension(
                    COLUMN_FACE.SIDE1,
                    COLUMN_FACE.SIDE3,
                    JOINT_REFERENCENAME_YTOP,
                    JOINT_REFERENCENAME_YBOTTOM,
                    JOINT_REFERENCENAME_CENTER_HORI,
                    columnLeader.X1BottomRebar,
                    columnLeader.X2BottomRebar,
                    !columnLeader.IsVinylDirectionTopAndBottomPcColumnPlan,
                    columnLeader.Is22VinylDirectionInside);

                if (!CreateSleeveDimension(
                    _viewSleeve,
                    line,
                    refArray,
                    new XYZ(SLEEVEDIMENSION_TEXT_MOVE, 0, 0),
                    XYZ.BasisY))
                    return false;
            }
            //260202部材図
            List<FamilyInstance> instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_StructConnections, Const.PCCOLUMNPLAN_HOOP_MAINREBARSET_TYPENAME);
            if (instances.Count > 0)
                _viewSleeve.HideElements(instances.Select(i => i.Id).ToArray());
            instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_StructConnections, Const.PCCOLUMNPLAN_TOPPLATE_TYPENAME);
            if (instances.Count > 0)
                _viewSleeve.HideElements(instances.Select(i => i.Id).ToArray());
            //instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_JOINT_TYPENAME);
            //if (instances.Count > 0)
            //    _viewSleeve.HideElements(instances.Select(i => i.Id).ToArray());

            instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_HOOP_BOTTOM_JOINT_TYPENAME);
            if (instances.Count > 0)
                _viewSleeve.UnhideElements(instances.Select(i => i.Id).ToArray());

            return true;
        }

        /// <summary>
        /// 注入排出管配置図の寸法①②③④の更新
        /// </summary>
        /// <returns></returns>
        bool UpdateInOutDimemsion(PcColumnPlanColumnModel columnLeader)
        {
            // 寸法①②
            {
                Line line1 = Line.CreateBound(
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, _columnPos.Y + SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER, _viewInout.Origin.Z),
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, _columnPos.Y + SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER, _viewInout.Origin.Z));

                Line line2 = Line.CreateBound(
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, _columnPos.Y - SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER, _viewInout.Origin.Z),
                    new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, _columnPos.Y - SLEEVEDIMENSION_VERPOS_FROMCOLUMNCENTER, _viewInout.Origin.Z));

                ReferenceArray refArray = CreateReferenceArrayForSleeveDimension(
                    COLUMN_FACE.SIDE4,
                    COLUMN_FACE.SIDE2,
                    JOINT_REFERENCENAME_XLEFT,
                    JOINT_REFERENCENAME_XRIGHT,
                    JOINT_REFERENCENAME_CENTER_VER,
                    columnLeader.Y1BottomRebar,
                    columnLeader.Y2BottomRebar,
                    columnLeader.IsVinylDirectionTopAndBottomPcColumnPlan,
                    columnLeader.Is22VinylDirectionInside);

                // 寸法①
                if (!CreateSleeveDimension(
                    _viewInout,
                    line1,
                    refArray,
                    new XYZ(0, SLEEVEDIMENSION_TEXT_MOVE, 0),
                    XYZ.BasisX))
                    return false;

                // 寸法②
                if (!CreateSleeveDimension(
                    _viewInout,
                    line2,
                    refArray,
                    new XYZ(0, SLEEVEDIMENSION_TEXT_MOVE, 0),
                    XYZ.BasisX))
                    return false;
            }

            // 寸法③④
            {
                Line line3 = Line.CreateBound(
                    new XYZ(_columnPos.X - SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE1].Origin.Y, _viewInout.Origin.Z),
                    new XYZ(_columnPos.X - SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE3].Origin.Y, _viewInout.Origin.Z));

                Line line4 = Line.CreateBound(
                    new XYZ(_columnPos.X + SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE1].Origin.Y, _viewInout.Origin.Z),
                    new XYZ(_columnPos.X + SLEEVEDIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnFaces[(int)COLUMN_FACE.SIDE3].Origin.Y, _viewInout.Origin.Z));


                ReferenceArray refArray = CreateReferenceArrayForSleeveDimension(
                    COLUMN_FACE.SIDE1,
                    COLUMN_FACE.SIDE3,
                    JOINT_REFERENCENAME_YTOP,
                    JOINT_REFERENCENAME_YBOTTOM,
                    JOINT_REFERENCENAME_CENTER_HORI,
                    columnLeader.X1BottomRebar,
                    columnLeader.X2BottomRebar,
                    !columnLeader.IsVinylDirectionTopAndBottomPcColumnPlan,
                    columnLeader.Is22VinylDirectionInside);

                // 寸法③
                if (!CreateSleeveDimension(
                    _viewInout,
                    line3,
                    refArray,
                    new XYZ(SLEEVEDIMENSION_TEXT_MOVE, 0, 0),
                    XYZ.BasisY))
                    return false;

                // 寸法④
                if (!CreateSleeveDimension(
                    _viewInout,
                    line4,
                    refArray,
                    new XYZ(SLEEVEDIMENSION_TEXT_MOVE, 0, 0),
                    XYZ.BasisY))
                    return false;
            }
            List<FamilyInstance> instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_StructConnections, Const.PCCOLUMNPLAN_HOOP_MAINREBARSET_TYPENAME);
            if (instances.Count > 0)
                _viewInout.HideElements(instances.Select(i => i.Id).ToArray());
            instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_StructConnections, Const.PCCOLUMNPLAN_HOOP_BOTTOM_JOINT_TYPENAME);
            if (instances.Count > 0)
                _viewInout.HideElements(instances.Select(i => i.Id).ToArray());
            instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_StructConnections, Const.PCCOLUMNPLAN_HOOP_JOINT_TYPENAME);
            if (instances.Count > 0)
                _viewInout.HideElements(instances.Select(i => i.Id).ToArray());
            instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_StructConnections, Const.PCCOLUMNPLAN_TOPPLATE_TYPENAME);
            if (instances.Count > 0)
                _viewInout.HideElements(instances.Select(i => i.Id).ToArray());
            instances = Utilities.GetFamilyInstanceListByTypeName(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_JOINT_TYPENAME);
            if (instances.Count > 0)
                _viewInout.HideElements(instances.Select(i => i.Id).ToArray());

            return true;
        }

        bool CreateSleeveDimension(View view, Line line, ReferenceArray refArray, XYZ textMove, XYZ textAdjustDir)
        {
            try
            {
                Dimension dim = CreateDimension(view, line, refArray);
                int segmentSize = dim.Segments.Size;
                if (segmentSize >= 4)
                {
                    dim.Segments.get_Item(1).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 2).TextPosition += textMove;
                }
                if (segmentSize >= 8)
                {
                    dim.Segments.get_Item(3).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 4).TextPosition += textMove;
                }
                if (segmentSize >= 12)
                {
                    dim.Segments.get_Item(5).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 6).TextPosition += textMove;
                }
                if (segmentSize >= 16)
                {
                    dim.Segments.get_Item(7).TextPosition += textMove;
                    dim.Segments.get_Item(segmentSize - 8).TextPosition += textMove;
                }
                if (segmentSize % 4 == 3)
                    dim.Segments.get_Item((segmentSize + 1) / 2 - 1).TextPosition += textMove;

                // 上段と下段でそれぞれ調整
                /*if (segmentSize >= 8)
                {
                    // 上段の1つめ
                    dim.Segments.get_Item(0).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_1ST_ADJUST;
                    dim.Segments.get_Item(segmentSize - 1).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_1ST_ADJUST;

                    // 下段の1つめ
                    dim.Segments.get_Item(1).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_1ST_ADJUST;
                    dim.Segments.get_Item(segmentSize - 2).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_1ST_ADJUST;
                }
                if (segmentSize >= 10)
                {
                    // 上段の2つめ
                    dim.Segments.get_Item(2).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_2ND_ADJUST;
                    dim.Segments.get_Item(segmentSize - 3).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_2ND_ADJUST;
                }
                if (segmentSize >= 10 && segmentSize % 2 == 0)
                {
                    // 中央
                    int center = segmentSize / 2 - 1;
                    dim.Segments.get_Item(center).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_CENTER_ADJUST;
                    dim.Segments.get_Item(segmentSize - center - 1).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_CENTER_ADJUST;
                }
                if (segmentSize >= 12)
                {
                    // 下段の2つめ
                    dim.Segments.get_Item(3).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_2ND_ADJUST;
                    dim.Segments.get_Item(segmentSize - 4).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_2ND_ADJUST;
                }
                if (segmentSize >= 14)
                {
                    // 上段の2つめ
                    dim.Segments.get_Item(4).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_3RD_ADJUST;
                    dim.Segments.get_Item(segmentSize - 5).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_3RD_ADJUST;
                }
                if (segmentSize >= 16)
                {
                    // 下段の2つめ
                    dim.Segments.get_Item(5).TextPosition -= textAdjustDir * SLEEVEDIMENSION_TEXT_3RD_ADJUST;
                    dim.Segments.get_Item(segmentSize - 6).TextPosition += textAdjustDir * SLEEVEDIMENSION_TEXT_3RD_ADJUST;
                }*/
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }


        ReferenceArray CreateReferenceArrayForSleeveDimension(
            COLUMN_FACE side1,
            COLUMN_FACE side2,
            string[] refName1,
            string[] refName2,
            string refCenter,
            int bottomRebar1,
            int bottomRebar2,
            bool bDir,
            bool b22Inside)
        {
            ReferenceArray refArray = new ReferenceArray();
            refArray.Append(_columnFaces[(int)side1].Reference);

            // 1本目追加
            refArray.Append(_jointSet.GetReferenceByName(refName1[0]));
            refArray.Append(_jointSet.GetReferenceByName(refName2[0]));
            if (bottomRebar2 >= 4 && bDir && !b22Inside)
            {
                // 2-2 外向き 追加
                refArray.Append(_jointSet.GetReferenceByName(refName1[1]));
                refArray.Append(_jointSet.GetReferenceByName(refName2[1]));
            }
            if (bottomRebar1 >= 4)
            {
                // 2本目追加
                refArray.Append(_jointSet.GetReferenceByName(refName1[2]));
                refArray.Append(_jointSet.GetReferenceByName(refName2[2]));
            }
            if ((bottomRebar2 >= 4 && bDir && b22Inside) || bottomRebar2 >= 6)
            {
                // 2-2 内向き または　2段筋の3本目 追加
                refArray.Append(_jointSet.GetReferenceByName(refName1[3]));
                refArray.Append(_jointSet.GetReferenceByName(refName2[3]));
            }
            if (bottomRebar2 == 5)
                refArray.Append(_jointSet.GetReferenceByName(refName1[3]));
            if (bottomRebar1 == 5)
                refArray.Append(_jointSet.GetReferenceByName(refName1[4]));
            if (bottomRebar1 >= 6)
            {
                // 3本目追加
                refArray.Append(_jointSet.GetReferenceByName(refName1[4]));
                refArray.Append(_jointSet.GetReferenceByName(refName2[4]));
            }
            if (bottomRebar2 == 7)
                refArray.Append(_jointSet.GetReferenceByName(refName1[5]));
            if (bottomRebar2 >= 8)
            {
                // 2段筋の4本目 追加
                refArray.Append(_jointSet.GetReferenceByName(refName1[5]));
                refArray.Append(_jointSet.GetReferenceByName(refName2[5]));
            }
            if (bottomRebar1 == 7)
                refArray.Append(_jointSet.GetReferenceByName(refName1[6]));
            if (bottomRebar1 >= 8)
            {
                // 4本目追加
                refArray.Append(_jointSet.GetReferenceByName(refName1[6]));
                refArray.Append(_jointSet.GetReferenceByName(refName2[6]));
            }
            /*if (bottomRebar1 % 2 == 1)
            {
                // 中央追加
                refArray.Append(_jointSet.GetReferenceByName(refCenter));
            }*/
            refArray.Append(_columnFaces[(int)side2].Reference);

            return refArray;
        }


        #endregion


        /// <summary>
        /// 配筋図に中止まり筋寸法更新
        /// </summary>
        /// <returns></returns>
        bool UpdateRebarCuttoffDimension(PcColumnPlanColumnModel columnLeader)
        {
            try
            {
                if (!columnLeader.HasCutOff)
                    return true;

                Line line = Line.CreateBound(
                    new XYZ(_columnPos.X + CUTOFF_DIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnPos.Y, _columnFaces[(int)COLUMN_FACE.BOTTOM].Origin.Z),
                    new XYZ(_columnPos.X + CUTOFF_DIMENSION_HORIPOS_FROMCOLUMNCENTER, _columnPos.Y, _columnFaces[(int)COLUMN_FACE.TOP].Origin.Z));

                if (columnLeader.LayerType == LAYER_TYPE.TOP ||
                    columnLeader.IsSplitBottomColumn && columnLeader.SplitTopColumn.LayerType == LAYER_TYPE.TOP)
                {
                    // 最上層中止まり筋の寸法作成
                    ReferenceArray refArray = CreateReferenceArray(
                        new Reference[]{
                            _column.GetReferenceByName(COLUMN_REFERENCENAME_REBARTOP),
                            _mainRebarSet.GetReferenceByName(REBAR_REFERENCENAME_UPPERCUTOF_BOTTOM)});

                    CreateDimension(_viewRebar, line, refArray);
                }
                else
                {
                    // 下の中止まり筋の寸法作成
                    ReferenceArray refArray = CreateReferenceArray(
                        new Reference[]{
                            _mainRebarSet.GetReferenceByName(REBAR_REFERENCENAME_LOWERVUTOFF_TOP),
                            _column.GetReferenceByName(COLUMN_REFERNECENAME_REBARBOTTOM)});

                    CreateDimension(_viewRebar, line, refArray);
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        bool UpdateViewRebarDimension(PcColumnPlanColumnModel columnLeader)
        {
            try
            {
                // 配筋図
                // 寸法⑬
                {
                    Line line = Line.CreateBound(
                        new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE4].Origin.X, _columnPos.Y, _baseElementLevel.get_BoundingBox(_viewRebar).Min.Z - SLEEVEDIMENSION_FROM_BASEELEMENTLEVEL),
                        new XYZ(_columnFaces[(int)COLUMN_FACE.SIDE2].Origin.X, _columnPos.Y, _baseElementLevel.get_BoundingBox(_viewRebar).Min.Z - SLEEVEDIMENSION_FROM_BASEELEMENTLEVEL));

                    ReferenceArray refArray = CreateReferenceArrayForSleeveDimension(
                        COLUMN_FACE.SIDE4,
                        COLUMN_FACE.SIDE2,
                        JOINT_REFERENCENAME_XLEFT,
                        JOINT_REFERENCENAME_XRIGHT,
                        JOINT_REFERENCENAME_CENTER_VER,
                        columnLeader.Y1BottomRebar,
                        0,
                        columnLeader.IsVinylDirectionTopAndBottomPcColumnPlan,
                        columnLeader.Is22VinylDirectionInside);

                    if (!CreateSleeveDimension(
                        _viewRebar,
                        line,
                        refArray,
                        new XYZ(0, 0, -SLEEVEDIMENSION_TEXT_MOVE),
                        XYZ.BasisX))
                        return false;
                }

            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        View GetSideView(COLUMN_FACE sideType)
        {
            switch (sideType)
            {
                case COLUMN_FACE.SIDE1:
                    return _viewA;
                case COLUMN_FACE.SIDE2:
                    return _viewC;
                case COLUMN_FACE.SIDE3:
                    return _viewD;
                //return _viewDIn;
                case COLUMN_FACE.SIDE4:
                    return _viewB;
            }
            return null;
        }


        Dimension CreateDimension(View view, Line line, ReferenceArray refArray, XYZ textMove = null)
        {
            Dimension dimension = _doc.Create.NewDimension(view, line, refArray);
            dimension.get_Parameter(BuiltInParameter.DIM_LEADER).Set(0);

            if (textMove != null)
            {
                foreach (DimensionSegment segment in dimension.Segments)
                {
                    segment.TextPosition += textMove;
                }
            }
            // 2つ並びならテキストを左右(上下)にずらす
            if (dimension.Segments.Size == 2)
            {
                if (Utilities.IsNearlyEqual(line.Direction.Y, 0))
                {
                    // 横並び
                    bool isFirstLeft = dimension.Segments.get_Item(0).TextPosition.X < dimension.Segments.get_Item(1).TextPosition.X;

                    dimension.Segments.get_Item(0).TextPosition = dimension.Segments.get_Item(0).TextPosition + new XYZ(
                        (isFirstLeft ? -1 : 1) * INSERTDIMENSION_TEXT_MOVE_HORI, 0, 0);
                    dimension.Segments.get_Item(1).TextPosition = dimension.Segments.get_Item(1).TextPosition + new XYZ(
                        (isFirstLeft ? 1 : -1) * INSERTDIMENSION_TEXT_MOVE_HORI, 0, 0);
                }
                else
                {
                    // 縦並び
                    bool isFirstBottom = dimension.Segments.get_Item(0).TextPosition.Y < dimension.Segments.get_Item(1).TextPosition.Y;
                    dimension.Segments.get_Item(0).TextPosition = dimension.Segments.get_Item(0).TextPosition + new XYZ(0,
                        (isFirstBottom ? -1 : 1) * INSERTDIMENSION_TEXT_MOVE_HORI, 0);
                    dimension.Segments.get_Item(1).TextPosition = dimension.Segments.get_Item(1).TextPosition + new XYZ(0,
                        (isFirstBottom ? 1 : -1) * INSERTDIMENSION_TEXT_MOVE_HORI, 0);
                }
            }

            return dimension;
        }

        ReferenceArray CreateReferenceArray(Reference[] refs)
        {
            ReferenceArray refArray = new ReferenceArray();

            foreach (Reference reference in refs)
                refArray.Append(reference);

            return refArray;
        }

        IndependentTag CreateSideInsertTag(View view, COLUMN_FACE sideType, List<FamilyInstance> topRowList, bool bLeft)
        {
            FamilyInstance insert = null;
            switch (sideType)
            {
                case COLUMN_FACE.SIDE1: // A面
                    if (bLeft)
                        insert = topRowList.OrderBy(x => (x.Location as LocationPoint).Point.X).First();
                    else
                        insert = topRowList.OrderByDescending(x => (x.Location as LocationPoint).Point.X).First();
                    break;
                case COLUMN_FACE.SIDE2:     // C面
                    if (bLeft)
                        insert = topRowList.OrderBy(x => (x.Location as LocationPoint).Point.Y).First();
                    else
                        insert = topRowList.OrderByDescending(x => (x.Location as LocationPoint).Point.Y).First();
                    break;
                case COLUMN_FACE.SIDE3: // D面内側
                    if (bLeft)
                        insert = topRowList.OrderByDescending(x => (x.Location as LocationPoint).Point.X).First();
                    else
                        insert = topRowList.OrderBy(x => (x.Location as LocationPoint).Point.X).First();
                    break;
                case COLUMN_FACE.SIDE4:     // B面
                    if (bLeft)
                        insert = topRowList.OrderByDescending(x => (x.Location as LocationPoint).Point.Y).First();
                    else
                        insert = topRowList.OrderBy(x => (x.Location as LocationPoint).Point.Y).First();
                    break;
            }
            XYZ insertPos = (insert.Location as LocationPoint).Point;

            return CreateSideInsertTag(view, sideType, insert, bLeft);
        }

        IndependentTag CreateSideInsertTag(View view, COLUMN_FACE sideType, FamilyInstance insert, bool bLeft)
        {
            XYZ pos = null;
            XYZ elbow = null;
            XYZ insertPos = (insert.Location as LocationPoint).Point;

            switch (sideType)
            {
                case COLUMN_FACE.SIDE1: // A面
                    pos = new XYZ(
                        _columnPos.X + (bLeft ? -1 : 1) * ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER,
                        insertPos.Y,
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    elbow = new XYZ(
                        _columnPos.X + (bLeft ? -1 : 1) * (ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH),
                        insertPos.Y,
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    break;
                case COLUMN_FACE.SIDE2:     // C面
                    pos = new XYZ(
                        insertPos.X,
                        _columnPos.Y + (bLeft ? -1 : 1) * ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER,
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    elbow = new XYZ(
                        insertPos.X,
                        _columnPos.Y + (bLeft ? -1 : 1) * (ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH),
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    break;
                case COLUMN_FACE.SIDE3: // D面内側
                    pos = new XYZ(
                        _columnPos.X + (bLeft ? 1 : -1) * ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER,
                        insertPos.Y,
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    elbow = new XYZ(
                        _columnPos.X + (bLeft ? 1 : -1) * (ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH),
                        insertPos.Y,
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);

                    break;
                case COLUMN_FACE.SIDE4:     // B面
                    pos = new XYZ(
                        insertPos.X,
                        _columnPos.Y + (bLeft ? 1 : -1) * ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER,
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    elbow = new XYZ(
                        insertPos.X,
                        _columnPos.Y + (bLeft ? 1 : -1) * (ATTACHEDPARTS_TAG_HORIPOS_FROMCENTER - ATTACHEDPARTS_TAG_SIDE_ELBOWLENGTH),
                        insertPos.Z + ATTACHEDPARTS_TAG_VERPOS_FROMREFERNCE);
                    break;
            }

            return CreateTag(view, new Reference(insert), pos, elbow);
        }

        /// <summary>
        /// インサートタグ作成
        /// </summary>
        /// <param name="view"></param>
        /// <param name="reference"></param>
        /// <param name="pos">柱中心からの位置</param>
        /// <param name="elbowPos">柱中心からのエルボ位置</param>
        /// <returns></returns>
        IndependentTag CreateTag(View view, Reference reference, XYZ pos, XYZ elbowPos, FamilySymbol tagSymbol = null, XYZ leaderPos = null)
        {
            IndependentTag tag = IndependentTag.Create(
                _doc,
                (tagSymbol == null ? _attachedPartsTagSymbol.Id : tagSymbol.Id),
                view.Id,
                reference,
                true,
                TagOrientation.Horizontal,
                XYZ.Zero);
            tag.TagHeadPosition = pos;
            tag.LeaderElbow = elbowPos;

            if (leaderPos != null)
            {
                tag.LeaderEndCondition = LeaderEndCondition.Free;
                tag.LeaderEnd = leaderPos;
            }

            return tag;
        }

        /// <summary>
        /// 納まり図更新
        /// </summary>
        /// <returns></returns>
        bool UpdateFittingImageViewport()
        {
            try
            {
                // 柱コーナーガード納まり図　コーナーガード4隅すべてないなら非表示
                if ((_cornerAb == null || !_cornerAb.IsValidObject) &&
                    (_cornerAc == null || !_cornerAc.IsValidObject) &&
                    (_cornerBd == null || !_cornerBd.IsValidObject) &&
                    (_cornerCd == null || !_cornerCd.IsValidObject))
                {
                    Viewport viewport = Utilities.GetViewportByViewName(_doc, _sheet, PCCOLUMNPLAN_TEMP_CORNERGUARD_FITTINGIMAGE_VIEWNAME);
                    if (viewport != null && viewport.IsValidObject)
                        _doc.Delete(viewport.Id);
                }

                // 先付部品の納まり図があるか
                List<AttachedPartModel> insertWithFitting = AttachedPartModels.FindAll(x => x.AttachedType == ATTACHEDPARTS_TYPE.INSERT && x.FittingImageFamilyName != string.Empty);
                if (insertWithFitting.Count == 0)
                    return true;

                ElementType viewportType = Utilities.GetViewportTypeByName(_doc, Properties.Resources.NAME_VIEWPORT_TYPENAME_NOTITLE);

                foreach (AttachedPartModel insertType in insertWithFitting)
                {
                    FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_GenericModel, insertType.FamilyName, insertType.TypeName);
                    string viewName = string.Format(Const.PCCOLUMNPLAN_INSERT_FITTINGIMAGE_VIEWNAME, symbol.LookupParameter(Const.ATTACHEDPARTS_PARAM_NAME).AsString());
                    Viewport viewport = Utilities.GetViewportByViewName(_doc, _sheet, viewName);

                    // この部材図にインサートが配置されているか
                    if (_insertList.FindAll(x => x.Symbol.FamilyName == insertType.FamilyName && x.Symbol.Name == insertType.TypeName).Count > 0)
                    {
                        // 配置されている→納まり図がなかったら配置
                        if (viewport == null)
                        {
                            View view = Utilities.GetViewByName(_doc, viewName);
                            viewport = Viewport.Create(_doc, _sheet.Id, view.Id, _fittingImagePosMap[viewName]);
                            if (viewportType != null && viewport.GetTypeId() != viewportType.Id)
                            {
                                viewport.ChangeTypeId(viewportType.Id);
                            }
                        }
                    }
                    else
                    {
                        // 配置されていない→納まり図が残っていたら削除
                        if (viewport != null && viewport.IsValidObject)
                            _doc.Delete(viewport.Id);
                    }
                }


            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }

        public PcColumnPlanDimensions(Document doc) : base(doc)
        {

        }

    }
}
