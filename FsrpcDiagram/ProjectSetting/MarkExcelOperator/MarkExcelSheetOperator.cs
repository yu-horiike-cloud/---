using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;

namespace FsrpcDiagram.ProjectSetting.MarkExcelOperator
{
	class MarkExcelSheetOperator : SheetManagerBase
	{
		/// <summary>
		/// データ開始行
		/// </summary>
		readonly int DATASTART_ROW = 3;

		readonly string BOOL_ON = "ON";

		enum COLUMN_TYPE
		{
			MARK = 1,						// 符号
			TOP_CHECKER_PLATE,				// 上部チェッカ―プレート設置
			//TOP_SHEACOTTER_WIDTH,			// 上部シアコッター幅
			TOP_SHEACOTTER_TAPER,			// 上部シアコッターテーパ幅
			TOP_SHEACOTTER_HEIGHT,			// 上部シアコッター高さ
			//BOTTOM_SHEACOTTER_WIDTH,		// 下部シアコッター幅
			//BOTTOM_SHEACOTTER_TAPER,		// 下部シアコッターテーパ幅
			//BOTTOM_SHEACOTTER_HEIGHT,		// 下部シアコッター深さ

			//251008
			SWALLOWLENGTH,					// 飲み込み長さ

			JOINT_TYPE,						// 継手タイプ
			CENTER_DISTANCE,                // 2-2塩ビ芯距離
			//SUPPLEMENT_REBAR,             // 補助筋：設置
			SUPPLEMENT_REBAR_DIAMETER,      // 補助筋：呼び径
			SUPPLEMENT_REBAR_TYPE,          // 補助筋：鉄筋種別
		}


		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="sheet"></param>
		public MarkExcelSheetOperator(Worksheet sheet) :  base(sheet)
		{
		}

		public List<MarkSettingModel> LoadMarkSettingList(CommonSettingModel common, out List<string> errMarkList)
		{
			List<MarkSettingModel> markSettingList = new List<MarkSettingModel>();

			errMarkList = new List<string>();

			object[,] datas = GetValues(DATASTART_ROW, (int)COLUMN_TYPE.MARK, GetLastUsedRow(), (int)COLUMN_TYPE.SUPPLEMENT_REBAR_TYPE);

			for(int i = 1; i <= datas.GetLength(0); i++)
			{
				try
				{
					MarkSettingModel markSetting = new MarkSettingModel(common)
					{
						Mark = (string)datas[i, (int)COLUMN_TYPE.MARK],
						TopCheckerPlate = (string)datas[i, (int)COLUMN_TYPE.TOP_CHECKER_PLATE] == BOOL_ON,
						//TopSheaCotterWidth = (double)datas[i, (int)COLUMN_TYPE.TOP_SHEACOTTER_WIDTH],
						TopSheaCotterTaper = (double)datas[i, (int)COLUMN_TYPE.TOP_SHEACOTTER_TAPER],
						TopSheaCotterHeight = (double)datas[i, (int)COLUMN_TYPE.TOP_SHEACOTTER_HEIGHT],
						//BottomSheaCotterWidth = (double)datas[i, (int)COLUMN_TYPE.BOTTOM_SHEACOTTER_WIDTH],
						//BottomSheaCotterTaper = (double)datas[i, (int)COLUMN_TYPE.BOTTOM_SHEACOTTER_TAPER],
						//BottomSheaCotterHeight = (double)datas[i, (int)COLUMN_TYPE.BOTTOM_SHEACOTTER_HEIGHT],
						CenterDistance = (double)datas[i, (int)COLUMN_TYPE.CENTER_DISTANCE],
						//SupplementRebar = (string)datas[i, (int)COLUMN_TYPE.SUPPLEMENT_REBAR] == BOOL_ON,
						SupplementRebarDiameter = (int)(double)datas[i, (int)COLUMN_TYPE.SUPPLEMENT_REBAR_DIAMETER],
					
						SupplementRebarType = (string)datas[i, (int)COLUMN_TYPE.SUPPLEMENT_REBAR_TYPE],

						//251008
						SwallowLength = (double)datas[i, (int)COLUMN_TYPE.SWALLOWLENGTH]
					};

					if (markSetting.SupplementRebarType == null || 
						string.IsNullOrEmpty(markSetting.SupplementRebarType) ||
						//markSetting.TopSheaCotterWidth < 0 ||
						markSetting.TopSheaCotterTaper < 0 ||
						markSetting.TopSheaCotterHeight < 0 ||
						//markSetting.BottomSheaCotterWidth < 0 ||
						//markSetting.BottomSheaCotterTaper < 0 ||
						//markSetting.BottomSheaCotterHeight < 0 ||
						markSetting.CenterDistance < 0 ||
						markSetting.SupplementRebarDiameter < 0)
					{
						errMarkList.Add(markSetting.Mark);
						continue;   // エラー行は読み飛ばし
					}

					if(!markSetting.SetJointType((string)datas[i, (int)COLUMN_TYPE.JOINT_TYPE]))
					{
						errMarkList.Add(markSetting.Mark);
						continue;   // エラー行は読み飛ばし
					}


					if(markSettingList.FindIndex(x => x.Mark == markSetting.Mark) < 0)
					{
						markSettingList.Add(markSetting);
					}
				}
				catch(Exception)
				{
					// エラーのある行は読み飛ばし
					if (datas.GetLength(0) > (int)COLUMN_TYPE.MARK &&
						datas[i, (int)COLUMN_TYPE.MARK] != null &&
						datas[i, (int)COLUMN_TYPE.MARK].GetType() == typeof(string))
						errMarkList.Add((string)datas[i, (int)COLUMN_TYPE.MARK]);
			
					continue;
				}
			}

			return markSettingList;
		}
	}
}
