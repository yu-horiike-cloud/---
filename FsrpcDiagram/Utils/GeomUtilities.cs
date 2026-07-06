using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.Utils
{
    /// <summary>
    /// ジオメトリ関連ツールクラス
    /// </summary>
    public static class GeomUtilities
    {
        public enum XYZ_INDEX
        {
            X = 0,
            Y,
            Z,
        }

        public static XYZ AdjustLocationOfWindproofBeam(FamilyInstance beam, bool bJointAtE0, bool bNeedAdjust = false)
        {
            if (null == beam || !(beam.Location is LocationCurve locCurve) || !(locCurve.Curve is Line line)) {
                return null;
            }
            if (bNeedAdjust)
            {
                XYZ adjust = new XYZ(0, beam.get_Parameter(BuiltInParameter.Y_OFFSET_VALUE).AsDouble(), beam.get_Parameter(BuiltInParameter.Z_OFFSET_VALUE).AsDouble());
                //XYZ direction = line.Direction;
                XYZ direction = null;
                if (Utilities.IsNearlyEqual(direction, XYZ.BasisX))
                    direction = XYZ.BasisX;
                else if (Utilities.IsNearlyEqual(direction, -XYZ.BasisX))
                    direction = -XYZ.BasisX;
                else if (Utilities.IsNearlyEqual(direction, XYZ.BasisY))
                    direction = XYZ.BasisY;
                else if (Utilities.IsNearlyEqual(direction, -XYZ.BasisY))
                    direction = -XYZ.BasisY;
                else if (Utilities.IsNearlyEqual(direction, XYZ.BasisZ))
                    direction = XYZ.BasisZ;
                else if (Utilities.IsNearlyEqual(direction, -XYZ.BasisZ))
                    direction = -XYZ.BasisZ;
                else
                    direction = line.Direction;
                double angle = beam.get_Parameter(BuiltInParameter.STRUCTURAL_BEND_DIR_ANGLE).AsDouble();
                Transform t = Transform.CreateRotation(bJointAtE0  ? -direction : direction, angle);
                XYZ rotated = t.OfPoint(adjust);                
                return line.GetEndPoint(bJointAtE0 ? 0 : 1).Add(rotated);
            }
            else
                return line.GetEndPoint(bJointAtE0 ? 0 : 1);
        }

        /// <summary>
        /// 指定ポイントがbox内に存在するか
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="box"></param>
        /// <returns></returns>
        public static bool IsPointInsideOfBoundingBox(XYZ pos, BoundingBoxXYZ box, bool bIgnoreZ = false, double approximate = 0, double zOffset = 0)
        {
            bool bInside = pos.X >= (box.Min.X - approximate) &&
                           pos.X <= (box.Max.X + approximate) &&
                           pos.Y >= (box.Min.Y - approximate) &&
                           pos.Y <= (box.Max.Y + approximate);
            if (!bIgnoreZ) {
                bInside &= (pos.Z + zOffset) >= (box.Min.Z - approximate) && (pos.Z + zOffset) <= (box.Max.Z + approximate);
            }

            return bInside;
        }

        /// <summary>
        /// 指定ポイントがbox内に存在するか(柱脚高さ確認)
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="box"></param>
        /// <returns></returns>
        public static bool IsPointInsideOfBoundingBoxAtJointCheck(FamilyInstance girder, XYZ pos, BoundingBoxXYZ box, double approximate = 0, double zOffset = 0)
        {
            bool bInside = pos.X >= (box.Min.X - approximate) &&
                           pos.X <= (box.Max.X + approximate) &&
                           pos.Y >= (box.Min.Y - approximate) &&
                           pos.Y <= (box.Max.Y + approximate);

            if (bInside) {

                bool isPointInBottom = (pos.Z + zOffset) >= (box.Min.Z - approximate);
                bool isPointInTop = (pos.Z + zOffset) <= (box.Max.Z + approximate);

                if (isPointInBottom && isPointInTop) {
                    return bInside;
                }
                else if (isPointInBottom && !isPointInTop) {
                    BoundingBoxXYZ girderBox = girder.get_BoundingBox(null);
                    if ((pos.Z + zOffset - box.Max.Z) < (girderBox.Max.Z - girderBox.Min.Z)) {
                        return bInside;
                    }
                    else {
                        return false;
                    }
                }
                else {
                    return false;
                }
            }
            else {
                return bInside;
            }
        }

        /// <summary>
        /// どれか一つでもbox内に存在するか
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="box"></param>
        /// <param name="bIgnoreZ"></param>
        /// <returns></returns>
        public static bool IsPointInsideOfBoundingBox(List<XYZ> posList, BoundingBoxXYZ box, bool bIgnoreZ = false, double approximate = 0)
        {
            foreach (XYZ pos in posList)
            {
                if (IsPointInsideOfBoundingBox(pos, box, bIgnoreZ, approximate))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 床の上端高さ取得
        /// 勾配がある場合は、指定位置での高さ
        /// </summary>
        /// <param name="floor"></param>
        /// <returns></returns>
        public static double GetTopHeightOfFloor(Element floor, XYZ pos)
        {
            // 勾配があるか
            Parameter topParam = floor.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_TOP);
            if (topParam.HasValue)
            {
                return topParam.AsDouble();
            }
            else
            {
                // 勾配がある場合の値取得

                // 上面を検索
                List<PlanarFace> faces = GetPlanarFaces(floor);
                double minAngle = faces.First().FaceNormal.AngleTo(XYZ.BasisZ);
                PlanarFace topFace = faces.First();
                for (int i = 1; i < faces.Count; i++)
                {
                    double angle = faces[i].FaceNormal.AngleTo(XYZ.BasisZ);
                    if (angle < minAngle)
                    {
                        topFace = faces[i];
                        minAngle = angle;
                    }
                }

                Line line = Line.CreateBound(new XYZ(pos.X, pos.Y, pos.Z - 100), new XYZ(pos.X, pos.Y, pos.Z + 100));
                XYZ intersect = GetIntersectPoint(topFace.FaceNormal, topFace.Origin, line);
                if (intersect != null)
                {
                    return intersect.Z;
                }
            }

            return 0;
        }

        /// <summary>
        /// 線と面の交差点取得
        /// </summary>
        /// <param name="faceNormal"></param>
        /// <param name="faceOrigin"></param>
        /// <param name="line"></param>
        /// <returns></returns>
        public static XYZ GetIntersectPoint(XYZ faceNormal, XYZ faceOrigin, Line line)
        {
            if (faceNormal == null ||
                faceOrigin == null ||
                line == null)
                return null;

            XYZ pos_a = line.GetEndPoint(0);
            XYZ pos_b = line.GetEndPoint(1);

            XYZ vec_pa = faceOrigin - pos_a;
            XYZ vec_pb = faceOrigin - pos_b;

            XYZ vec_ab = pos_b - pos_a;

            double dot_pa = vec_pa.DotProduct(faceNormal);
            double dot_pb = vec_pb.DotProduct(faceNormal);

            if (Math.Abs(dot_pa) < 0.00001)
                dot_pa = 0.0;

            if (Math.Abs(dot_pb) < 0.00001)
                dot_pb = 0.0;

            if (dot_pa == 0.0 && dot_pb == 0.0)
                return null;

            XYZ intersect = pos_a + vec_ab * (Math.Abs(dot_pa) / (Math.Abs(dot_pa) + Math.Abs(dot_pb)));

            return intersect;

        }

        /// <summary>
        /// 要素のface取得
        /// </summary>
        /// <param name="elem"></param>
        /// <returns></returns>
        public static List<PlanarFace> GetPlanarFaces(Element elem, bool bComputeReference = false)
        {
            Autodesk.Revit.DB.Options opt = new Autodesk.Revit.DB.Options()
            {
                IncludeNonVisibleObjects = true,
                ComputeReferences = bComputeReference,
            };
            GeometryElement geom = elem.get_Geometry(opt);

            List<PlanarFace> faces = new List<PlanarFace>();
            GetPlanarFaces(geom, ref faces);
            return faces;
        }

        public static bool GetTopBottomEdgeForReference(Element elem, View view, out Edge top, out Edge bottom)
        {
            top = bottom = null;
            List<Edge> edges = new List<Edge>();
            GetEdges(elem.get_Geometry(new Autodesk.Revit.DB.Options() { View = view, ComputeReferences = true }), ref edges);
            if (edges.Count == 0)
                return true;
            GetHorizontalEdges(edges, out Dictionary<Edge, Line> horEdges);

            // 上端の取得
            try
            {
                top = horEdges.OrderByDescending(x => x.Value.Origin.Z).First().Key;
            }
            catch (Exception)
            {

            }

            // 下端の取得
            try
            {
                bottom = horEdges.OrderBy(x => x.Value.Origin.Z).First().Key;
            }
            catch (Exception)
            {

            }

            return true;
        }

        public static void GetHorizontalEdges(List<Edge> edges, out Dictionary<Edge, Line> horEdgeDic)
        {
            horEdgeDic = new Dictionary<Edge, Line>();
            foreach (Edge edge in edges)
            {
                Line line = edge.AsCurve() as Line;
                if (Utilities.IsNearlyEqual(line.Direction, XYZ.BasisX) || Utilities.IsNearlyEqual(line.Direction, -XYZ.BasisX))
                    horEdgeDic.Add(edge, line);
            }
        }

        public static bool GetTopBottomFaceForReference(Element elem, View view, out PlanarFace top, out PlanarFace bottom)
        {
            top = bottom = null;
            // 要素の面情報取得
            List<PlanarFace> planarFaces = new List<PlanarFace>();
            GetPlanarFaces(elem.get_Geometry(new Autodesk.Revit.DB.Options() { View = view, ComputeReferences = true }), ref planarFaces);
            // nullのPlanarFaceを削除
            for (int i = planarFaces.Count - 1; i >= 0; i--)
            {
                PlanarFace face = planarFaces[i];
                if (null == face)
                    planarFaces.RemoveAt(i);
            }
            if (planarFaces.Count == 0)
                return true;
            // 上端の面取得
            try
            {
                top = planarFaces.FindAll(x => x.Reference != null && Utilities.IsNearlyEqual(x.FaceNormal, XYZ.BasisZ)).OrderBy(x => x.Origin.Z).First();
            }
            catch (Exception)
            {
                double minAngle = 0;
                bool bFirst = true;
                for (int i = 0; i < planarFaces.Count; i++)
                {
                    if (planarFaces[i].Reference == null)
                        continue;

                    if (bFirst)
                    {
                        minAngle = planarFaces[i].FaceNormal.AngleTo(XYZ.BasisZ);
                        top = planarFaces[i];
                        bFirst = false;
                    }
                    else
                    {
                        double angle = planarFaces[i].FaceNormal.AngleTo(XYZ.BasisZ);
                        if (angle < minAngle)
                        {
                            top = planarFaces[i];
                            minAngle = angle;
                        }
                    }
                }
            }

            //　下端の面取得
            try
            {
                bottom = planarFaces.FindAll(x => x.Reference != null && Utilities.IsNearlyEqual(x.FaceNormal, -XYZ.BasisZ)).OrderByDescending(x => x.Origin.Z).First();
            }
            catch (Exception)
            {
                double minAngle = 0;
                bool bFirst = true;
                for (int i = 0; i < planarFaces.Count; i++)
                {
                    if (planarFaces[i].Reference == null)
                        continue;

                    if (bFirst)
                    {
                        minAngle = planarFaces[i].FaceNormal.AngleTo(-XYZ.BasisZ);
                        bottom = planarFaces[i];
                        bFirst = false;
                    }
                    else
                    {
                        double angle = planarFaces[i].FaceNormal.AngleTo(-XYZ.BasisZ);
                        if (angle < minAngle)
                        {
                            bottom = planarFaces[i];
                            minAngle = angle;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// ソリッド情報取得
        /// </summary>
        /// <param name="geom"></param>
        /// <param name="solids"></param>
        /// <returns></returns>
        public static void GetPlanarFaces(GeometryElement geom, ref List<PlanarFace> planarFaces)
        {
            foreach (GeometryObject obj in geom)
            {
                Type type = obj.GetType();
                if (type == typeof(GeometryInstance))
                {
                    GeometryInstance geomInstance = obj as GeometryInstance;
                    GetPlanarFaces(geomInstance.GetInstanceGeometry(), ref planarFaces);
                }
                else if (type == typeof(Solid))
                {
                    Solid solid = obj as Solid;

                    foreach (Face face in solid.Faces)
                    {
                        if (face.GetType() != typeof(PlanarFace))
                            continue;
                        PlanarFace planarFace = face as PlanarFace;
                        if (planarFace != null)
                            planarFaces.Add(planarFace);
                    }
                }
            }
        }

        public static void GetEdges(GeometryElement geom, ref List<Edge> edges)
        {
            foreach (GeometryObject obj in geom)
            {
                Type type = obj.GetType();
                if (type == typeof(GeometryInstance))
                {
                    GeometryInstance geomInstance = obj as GeometryInstance;
                    GetEdges(geomInstance.GetInstanceGeometry(), ref edges);
                }
                else if (type == typeof(Solid))
                {
                    Solid solid = obj as Solid;
                    foreach (Edge edge in solid.Edges)
                        edges.Add(edge);
                }
            }
        }

        /// <summary>
        /// Faceとptの距離取得
        /// </summary>
        /// <param name="face"></param>
        /// <param name="pt"></param>
        /// <returns></returns>
        public static double GetDistance(PlanarFace face, XYZ pt)
        {
            Plane plane = Plane.CreateByNormalAndOrigin(face.FaceNormal, face.Origin);
            plane.Project(pt, out UV uv, out double distance);

            return distance;
        }

        public static double[] ConvertFromXYZ(XYZ point)
        {
            if (point == null)
                return null;
            return new double[] { point.X, point.Y, point.Z };
        }

        public static XYZ ConvertToXYZ(double[] loc)
        {
            if (loc == null || loc.Length < Enum.GetNames(typeof(XYZ_INDEX)).Length)
                return null;
            return new XYZ(loc[(int)XYZ_INDEX.X], loc[(int)XYZ_INDEX.Y], loc[(int)XYZ_INDEX.Z]);
        }

    }
}
