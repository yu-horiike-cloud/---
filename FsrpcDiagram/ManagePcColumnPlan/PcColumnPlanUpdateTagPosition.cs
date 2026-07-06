using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    class PcColumnPlanUpdateTagPosition : PcColumnPlanOpeationBase
    {
        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="doc"></param>
        public PcColumnPlanUpdateTagPosition(Document doc) : base(doc)
        {

        }

        public bool Execute()
        {
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_UPDATE_PCCOLUMNPLAN))
            {
                try
                {
                    // 左下主筋位置取得
                    XYZ pos = GetLeftBottomMainRebarPosition();

                    t.Start();

                    UpdateSleeveViewTagLeaderEndPosition(pos);

                    UpdateTopSectionViewTagLeaderEndPosition(pos);

                    UpdateMiddleSectionViewTagLeaderEndPosition(pos);

                    t.Commit();
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }


            return true;
        }

        /// <summary>
        /// スリーブ部断面図ビュー　タグ先端更新
        /// </summary>
        /// <returns></returns>
        void UpdateSleeveViewTagLeaderEndPosition(XYZ leftBottomRebarPos)
        {
            //スリーブ部断面図のタグ取得
            View sleeveView = Utilities.GetViewByName(_doc, Const.PCCOLUMNPLAN_VIEWPLANNAME_SLEEVESECTION);
            List<Element> tagList = Utilities.GetElementListOnView(_doc, sleeveView, BuiltInCategory.OST_StructConnectionTags);

            // スリーブタグ
            IndependentTag sleeveTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_JOINTTAG_FAMILYTYPENAME) as IndependentTag;
            sleeveTag.LeaderEnd = leftBottomRebarPos;

            // 帯筋タグ
            IndependentTag hoopTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_HOOPREBARTAG_FAMILYTYPENAME) as IndependentTag;

            // 帯筋右側中央の位置取得
            XYZ hoopPos = GetRightMiddleHoopPosition(hoopTag.GetTaggedLocalElement());

            // タグ先端更新
            hoopTag.LeaderEnd = hoopPos;
        }

        /// <summary>
        /// 柱頭部断面図ビュー　タグ先端更新
        /// </summary>
        void UpdateTopSectionViewTagLeaderEndPosition(XYZ leftBottomRebarPos)
        {
            View topSectionView = Utilities.GetViewByName(_doc, Const.PCCOLUMNPLAN_VIEWPLANNAME_TOPSECTION);
            List<Element> tagList = Utilities.GetElementListOnView(_doc, topSectionView, BuiltInCategory.OST_StructConnectionTags);

            // 主筋タグ
            IndependentTag mainRebarTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_MAINREBARTAG_FAMILYTYPENAME) as IndependentTag;
            mainRebarTag.LeaderEnd = leftBottomRebarPos;

            // 帯筋タグ
            IndependentTag hoopTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_HOOPREBARTAG_FAMILYTYPENAME) as IndependentTag;

            // 帯筋右側中央の位置取得
            Element hoop = hoopTag.GetTaggedLocalElement();
            XYZ hoopPos = GetRightMiddleHoopPosition(hoop);

            // タグ先端更新
            hoopTag.LeaderEnd = hoopPos;

            // 補助筋タグ
            IndependentTag subRebarTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_SUBREBARTAG_FAMILYTYPENAME) as IndependentTag;
            if (subRebarTag != null)
            {
                // 帯筋下中央の位置に配置する
                subRebarTag.LeaderEnd = GetBottomMiddleHoopPosition(hoop);
            }


        }

        /// <summary>
        /// 中間部断面図ビュー　タグ先端更新
        /// </summary>
        void UpdateMiddleSectionViewTagLeaderEndPosition(XYZ leftBottomRebarPos)
        {
            View middleSectionView = Utilities.GetViewByName(_doc, Const.PCCOLUMNPLAN_VIEWPLANNAME_MIDDLESECTION);
            List<Element> tagList = Utilities.GetElementListOnView(_doc, middleSectionView, BuiltInCategory.OST_StructConnectionTags);

            // 主筋タグ
            IndependentTag mainRebarTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_MAINREBARTAG_FAMILYTYPENAME) as IndependentTag;
            mainRebarTag.LeaderEnd = leftBottomRebarPos;

            // 帯筋タグ
            IndependentTag hoopTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_HOOPREBARTAG_FAMILYTYPENAME) as IndependentTag;

            // 帯筋右側中央の位置取得
            Element hoop = hoopTag.GetTaggedLocalElement();
            XYZ hoopPos = GetRightMiddleHoopPosition(hoop);

            // タグ先端更新
            hoopTag.LeaderEnd = hoopPos;

            //// 補助筋タグ
            //IndependentTag subRebarTag = tagList.Find(x => x.Name == Const.PCCOLUMNPLAN_SUBREBARTAG_FAMILYTYPENAME) as IndependentTag;
            //if (subRebarTag != null)
            //{
            //	// 帯筋下中央の位置に配置する
            //	subRebarTag.LeaderEnd = GetBottomMiddleHoopPosition(hoop);
            //}
        }


        /// <summary>
        /// 左下の主筋位置取得
        /// </summary>
        /// <returns></returns>
        XYZ GetLeftBottomMainRebarPosition()
        {
            List<FamilyInstance> mainRebarList = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_PipeAccessory, Const.PCCOLUMNPLAN_MAINREBAR_FAMILYNAME);

            double minX = mainRebarList.Min(x => (x.Location as LocationPoint).Point.X);
            double minY = mainRebarList.Min(x => (x.Location as LocationPoint).Point.Y);

            return new XYZ(minX, minY, 0);
        }

        /// <summary>
        /// 帯筋右中央の位置取得
        /// </summary>
        /// <param name="hoop"></param>
        /// <returns></returns>
        XYZ GetRightMiddleHoopPosition(Element hoop)
        {
            BoundingBoxXYZ box = hoop.get_BoundingBox(null);

            XYZ center = (box.Min + box.Max) / 2;

            double width = hoop.LookupParameter(Const.PCCOLUMNPLAN_HOOPREBARPARAM_WIDTH).AsDouble();

            return new XYZ(center.X + width / 2, center.Y, 0);
        }

        /// <summary>
        /// 帯筋下中央の位置取得
        /// </summary>
        /// <param name="hoop"></param>
        /// <returns></returns>
        XYZ GetBottomMiddleHoopPosition(Element hoop)
        {
            BoundingBoxXYZ box = hoop.get_BoundingBox(null);

            XYZ center = (box.Min + box.Max) / 2;

            double depth = hoop.LookupParameter(Const.PCCOLUMNPLAN_HOOPREBARPARAM_DEPTH).AsDouble();

            return new XYZ(center.X, center.Y - depth / 2, 0);
        }
    }
}
