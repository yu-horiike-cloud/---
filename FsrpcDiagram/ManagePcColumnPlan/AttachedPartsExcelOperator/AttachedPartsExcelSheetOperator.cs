using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.IO;

namespace FsrpcDiagram.ManagePcColumnPlan.AttachedPartsExcelOperator
{
    class AttachedPartsExcelSheetOperator : SheetManagerBase
    {
        /// <summary>
        /// データ開始行
        /// </summary>
        readonly int DATASTART_ROW = 2;

        enum COLUMN_TYPE
        {
            FILEPATH = 1,
            FAMILYNAME,
            TYPENAME,
            ATTACHEDTYPE,
            FITINGIMAGE
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="sheet"></param>
        public AttachedPartsExcelSheetOperator(Worksheet sheet) : base(sheet)
        {
        }

        /// <summary>
        /// 先付部品ファイル情報取得
        /// </summary>
        /// <param name="relativeFolder"></param>
        /// <param name="errRowList"></param>
        /// <returns></returns>
        public List<AttachedPartModel> LoadAttachedPartsList(string relativeFolder, out List<int> errRowList)
        {
            List<AttachedPartModel> attachedPartsList = new List<AttachedPartModel>();

            errRowList = new List<int>();

            object[,] datas = GetValues(DATASTART_ROW, (int)COLUMN_TYPE.FILEPATH, GetLastUsedRow(), (int)COLUMN_TYPE.FITINGIMAGE);

            for (int i = 1; i <= datas.GetLength(0); i++)
            {
                try
                {
                    if (!IsFileExist((string)datas[i, (int)COLUMN_TYPE.FILEPATH], relativeFolder, out string absolutePath))
                    {
                        errRowList.Add(i + 1);
                        continue;
                    }

                    // 先付部品タイプ名称確認		
                    string fittingImagePath = string.Empty;
                    if (datas[i, (int)COLUMN_TYPE.FITINGIMAGE] != null &&
                        (string)datas[i, (int)COLUMN_TYPE.FITINGIMAGE] != string.Empty)
                    {
                        if (!IsFileExist((string)datas[i, (int)COLUMN_TYPE.FITINGIMAGE], relativeFolder, out fittingImagePath))
                        {
                            errRowList.Add(i + 1);
                            continue;
                        }
                    }

                    AttachedPartModel attachedPartModel = new AttachedPartModel()
                    {
                        Path = absolutePath,
                        FamilyName = (string)datas[i, (int)COLUMN_TYPE.FAMILYNAME],
                        TypeName = (string)datas[i, (int)COLUMN_TYPE.TYPENAME],
                        AttachedType = Utils.Const.GetAttachedTypeByName((string)datas[i, (int)COLUMN_TYPE.ATTACHEDTYPE]),
                        FittingImagePath = fittingImagePath,
                        FittingImageFamilyName = (fittingImagePath == string.Empty) ? string.Empty : Path.GetFileNameWithoutExtension(fittingImagePath),
                    };

                    // 先付部品タイプが無効
                    if (attachedPartModel.AttachedType == Utils.Const.ATTACHEDPARTS_TYPE.INVALID)
                    {
                        errRowList.Add(i + 1);
                        continue;
                    }

                    // 先付部品対応が避雷導体用電線で納まり図が定義されている
                    if (attachedPartModel.AttachedType == Utils.Const.ATTACHEDPARTS_TYPE.CONDUCTOR &&
                        attachedPartModel.FittingImagePath.Length > 0)
                    {
                        errRowList.Add(i + 1);
                        continue;
                    }


                    if (attachedPartsList.FindIndex(x => x.FamilyName == attachedPartModel.FamilyName && x.TypeName == attachedPartModel.TypeName) < 0)
                        attachedPartsList.Add(attachedPartModel);

                }
                catch (Exception)
                {
                    // エラーのある行は読み飛ばし→エラー行に追加
                    errRowList.Add(i - +1);
                    continue;
                }
            }

            return attachedPartsList;
        }

        bool IsFileExist(string path, string relativeFolder, out string absolutePath)
        {
            absolutePath = path;
            if (File.Exists(absolutePath))
                return true;

            absolutePath = Path.Combine(relativeFolder, path);
            if (File.Exists(absolutePath))
                return true;

            return false;
        }
    }
}
