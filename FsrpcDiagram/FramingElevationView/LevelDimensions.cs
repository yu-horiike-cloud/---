using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.FramingElevationView
{
	/// <summary>
	/// 軸組図のレベル間寸法
	/// </summary>
	class LevelDimensions
	{
		ReferenceArray _refArrayAll;
		//Line _lineAll;

		ReferenceArray _refArrayEach;
		//Line _lineEach;

		DimensionType _dimensionType;
		List<Level> _levels;
		double _interval;
		bool _bXAxis;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="bXAxis"></param>
		/// <param name="levels"></param>
		/// <param name="interval"></param>
		/// <param name="dimensionType"></param>
		/// <param name="view"></param>
		public LevelDimensions(bool bXAxis, List<Level> levels, double interval, DimensionType dimensionType, View view)
		{
			_dimensionType = dimensionType;
			_levels = levels;
			_interval = interval;
			_bXAxis = bXAxis;

			List<Level> levelsOnView = _levels.FindAll(x => x.get_BoundingBox(view) != null);
			if (levelsOnView.Count == 0)
				return;

			if (!bXAxis)
			{
				double leftEnd = levelsOnView.Min(x => x.get_BoundingBox(view).Min.Y);
				_refArrayAll = Utilities.CreateRefArrayFirstAndLast(levels.Select(x => (x as Element)).ToList());
				_refArrayEach = Utilities.CreateRefArrayAll(levels.Select(x => (x as Element)).ToList());
			}
			else
			{
				double leftEnd = levelsOnView.Min(x => x.get_BoundingBox(view).Min.X);
				{
					_refArrayAll = Utilities.CreateRefArrayFirstAndLast(levels.Select(x => (x as Element)).ToList());
					_refArrayEach = Utilities.CreateRefArrayAll(levels.Select(x => (x as Element)).ToList());
				}
			}
		}

		public bool Create(View view)
		{
			return Create(view, out Dimension dimensionAll, out Dimension dimensionEach);
		}

		/// <summary>
		/// 寸法作成
		/// </summary>
		/// <param name="view"></param>
		/// <returns></returns>
		public bool Create(View view, out Dimension dimensionAll, out Dimension dimensionEach)
		{
			Document doc = view.Document;
			dimensionAll = null;
			dimensionEach = null;

			if (!CreateLine(view, out Line lineAll, out Line lineEach))
				return true;

			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CREATE_DIMENSION))
			{
				try
				{
					if (t.Start() == TransactionStatus.Started)
					{						
						{
							// 全レベル間寸法
							dimensionAll = doc.Create.NewDimension(view, lineAll, _refArrayAll);
							if (dimensionAll.GetTypeId() != _dimensionType.Id)
								dimensionAll.ChangeTypeId(_dimensionType.Id);
						}

						{
							// レベル間寸法
							dimensionEach = doc.Create.NewDimension(view, lineEach, _refArrayEach);
							if (dimensionEach.GetTypeId() != _dimensionType.Id)
								dimensionEach.ChangeTypeId(_dimensionType.Id);
						}
					}
					t.Commit();
				}
				catch(Exception e)
				{
					Utilities.ShowExceptionMessage(e.Message);
					return false;
				}
			}
			return true;
		}

		bool CreateLine(View view, out Line lineAll, out Line lineEach)
		{
			lineAll = null;
			lineEach = null;
			List<Level> levelsOnView = _levels.FindAll(x => x.get_BoundingBox(view) != null);
			if (levelsOnView.Count == 0)
				return false;

			if (!_bXAxis)
			{
				double leftEnd = levelsOnView.Min(x => x.get_BoundingBox(view).Min.Y);
				lineAll = Line.CreateBound(
					new XYZ(0, leftEnd - 2 * _interval, _levels.First().Elevation),
					new XYZ(0, leftEnd - 2 * _interval, _levels.Last().Elevation));

				lineEach = Line.CreateBound(
					new XYZ(0, leftEnd - _interval, _levels.First().Elevation),
					new XYZ(0, leftEnd - _interval, _levels.Last().Elevation));
			}
			else
			{
				double leftEnd = levelsOnView.Min(x => x.get_BoundingBox(view).Min.X);
				{
					lineAll = Line.CreateBound(
						new XYZ(leftEnd - 2 * _interval, 0, _levels.First().Elevation),
						new XYZ(leftEnd - 2 * _interval, 0, _levels.Last().Elevation));


					lineEach = Line.CreateBound(
						new XYZ(leftEnd - _interval, 0, _levels.First().Elevation),
						new XYZ(leftEnd - _interval, 0, _levels.Last().Elevation));
				}
			}

			return true;
		}


		
	}
}
