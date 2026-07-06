using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.FramingElevationView
{
	/// <summary>
	/// 軸組図の通芯間寸法
	/// </summary>
	class GridDimensions
	{
		bool _bXAxis;
		List<Grid> _gridList;
		DimensionType _dimensionType;
		double _interval;

		public GridDimensions(bool bXAxis, List<Grid> gridList, DimensionType dimensionType, double interval)
		{
			_bXAxis = bXAxis;
			_gridList = gridList;
			_dimensionType = dimensionType;
			_interval = interval;
		}

		public bool Create(
			ViewSection view,
			int startIndex,
			int lastIndex)
		{
			List<Grid> filteredList = _gridList.GetRange(startIndex, lastIndex - startIndex + 1).FindAll(x => Utilities.IsElementVisibleInView(view, x));
			if (filteredList.Count < 2)
				return true;			// 2本以上で寸法作成
			
			Document doc = view.Document;
			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CREATE_DIMENSION))
			{
				try
				{
					if (t.Start() == TransactionStatus.Started)
					{
						if (_bXAxis)
						{
							double bottom = filteredList.First().GetExtents().MinimumPoint.Z;
							{
								ReferenceArray refArray = Utilities.CreateRefArrayFirstAndLast(filteredList.Select(x => x as Element).ToList());

								Line line = Line.CreateBound(
									new XYZ((filteredList.First().Curve as Line).Origin.X, 0, bottom - _interval * 3),
									new XYZ((filteredList.Last().Curve as Line).Origin.X, 0, bottom - _interval * 3));

								// 通芯寸法
								Dimension dimension = doc.Create.NewDimension(view, line, refArray);
								if (dimension.GetTypeId() != _dimensionType.Id)
									dimension.ChangeTypeId(_dimensionType.Id);
							}

							// Y方向 各通芯間の寸法
							{
								ReferenceArray refArray = Utilities.CreateRefArrayAll(filteredList.Select(x => x as Element).ToList());

								Line line = Line.CreateBound(
									new XYZ((filteredList.First().Curve as Line).Origin.X, 0, bottom - _interval * 2),
									new XYZ((filteredList.Last().Curve as Line).Origin.X, 0, bottom - _interval * 2));

								// 通芯寸法
								Dimension dimension = doc.Create.NewDimension(view, line, refArray);
								if (dimension.GetTypeId() != _dimensionType.Id)
									dimension.ChangeTypeId(_dimensionType.Id);
							}
						}
						else
						{
							double bottom = filteredList.First().GetExtents().MinimumPoint.Z;
							// X方向　全通芯間の寸法
							{
								ReferenceArray refArray = Utilities.CreateRefArrayFirstAndLast(filteredList.Select(x => x as Element).ToList());

								Line line = Line.CreateBound(
									new XYZ(0, (filteredList.First().Curve as Line).Origin.Y, bottom - _interval * 3),
									new XYZ(0, (filteredList.Last().Curve as Line).Origin.Y, bottom - _interval * 3));

								// 通芯寸法
								Dimension dimension = doc.Create.NewDimension(view, line, refArray);
								if (dimension.GetTypeId() != _dimensionType.Id)
									dimension.ChangeTypeId(_dimensionType.Id);

							}
							// X方向 各通芯間の寸法
							{
								ReferenceArray refArray = Utilities.CreateRefArrayAll(filteredList.Select(x => x as Element).ToList());

								Line line = Line.CreateBound(
									new XYZ(0, (filteredList.First().Curve as Line).Origin.Y, bottom - _interval * 2),
									new XYZ(0, (filteredList.Last().Curve as Line).Origin.Y, bottom - _interval * 2));

								// 通芯寸法
								Dimension dimension = doc.Create.NewDimension(view, line, refArray);
								if (dimension.GetTypeId() != _dimensionType.Id)
									dimension.ChangeTypeId(_dimensionType.Id);
							}
						}
					}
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
	}
}
