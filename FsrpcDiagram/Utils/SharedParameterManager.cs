using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using System;

namespace FsrpcDiagram.Utils
{
	/// <summary>
	/// 共有パラメータ読み込みクラス
	/// </summary>
	class SharedParameterManager
	{

		Document _doc;
		Application _app;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="doc"></param>
		public SharedParameterManager(Document doc)
		{
			_doc = doc;
			_app = doc.Application;
		}

		/// <summary>
		///  キープランビューに必要な共有パラメータ設定
		/// </summary>
		/// <returns></returns>
		public bool SetKeyPlanParam()
		{
			if (!OpenSharedParamFile(Const.SHAREDPARAM_GROUP_KEYPLAN, out DefinitionGroup group, out string currentFile))
				return false;

			// カテゴリセット 構造柱
			CategorySet columnSet = _app.Create.NewCategorySet();
			columnSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_StructuralColumns));

			// 既にパラメータが設定済みか
			if (HasParam(group, columnSet, Const.COLUMN_PARAM_CASTDIRECTION) &&
				HasParam(group, columnSet, Const.COLUMN_PARAM_CORNER_LEFTTOP) &&
				HasParam(group, columnSet, Const.COLUMN_PARAM_CORNER_RIGHTTOP) &&
				HasParam(group, columnSet, Const.COLUMN_PARAM_CORNER_LEFTBOTTOM) &&
				HasParam(group, columnSet, Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM) &&
				HasParam(group, columnSet, Const.KEYPLAN_PARAM_CORNER_HEIGHT) &&
				HasParam(group, columnSet, Const.KEYPLAN_PARAM_COLUMNSPLIT) &&
				HasParam(group, columnSet, Const.KEYPLAN_PARAM_SPLITHEIGHT))
			{
				_app.SharedParametersFilename = currentFile;
				return true;
			}

			using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SHAREDPARAM))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					SetParam(group, columnSet, Const.COLUMN_PARAM_CASTDIRECTION, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.COLUMN_PARAM_CORNER_LEFTTOP, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.COLUMN_PARAM_CORNER_RIGHTTOP, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.COLUMN_PARAM_CORNER_LEFTBOTTOM, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.KEYPLAN_PARAM_CORNER_HEIGHT, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.KEYPLAN_PARAM_COLUMNSPLIT, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.KEYPLAN_PARAM_SPLITHEIGHT, BuiltInParameterGroup.INVALID);
				}
				t.Commit();
			}

			_app.SharedParametersFilename = currentFile;

			return true;
		}

		/// <summary>
		/// モデル変換に必要な共有パラメータ設定
		/// </summary>
		/// <returns></returns>
		public bool SetConvertModelParam()
		{
			if (!OpenSharedParamFile(Const.SHAREDPARAM_GROUP_KEYPLAN, out DefinitionGroup group, out string currentFile))
				return false;

			// カテゴリセット 構造柱
			CategorySet columnSet = _app.Create.NewCategorySet();
			columnSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_StructuralColumns));

			// 既にパラメータが設定済みか
			if (HasParam(group, columnSet, Const.KEYPLAN_PARAM_PCNAME))
			{
				_app.SharedParametersFilename = currentFile;
				return true;
			}

			using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SHAREDPARAM))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					SetParam(group, columnSet, Const.KEYPLAN_PARAM_PCNAME, BuiltInParameterGroup.INVALID);
				}
				t.Commit();
			}

			_app.SharedParametersFilename = currentFile;

			return true;
		}

        /// <summary>
        /// 主筋計画図に必要な共有パラメータ設定
        /// </summary>
        /// <returns></returns>
        public bool SetRebarPlanParam()
        {
            if (!OpenSharedParamFile(Const.SHAREDPARAM_GROUP_REBAR, out DefinitionGroup group, out string currentFile))
                return false;
            // カテゴリセット 構造柱
            CategorySet columnSet = _app.Create.NewCategorySet();
            columnSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_StructuralColumns));

            // 既にパラメータが設定済みか
            if (HasParam(group, columnSet, Const.REBAR_PARAM_MAINREBARGROUP) &&
                HasParam(group, columnSet, Const.REBAR_PARAM_LAYERTYPE) &&
                HasParam(group, columnSet, Const.REBAR_PARAM_CUTOFFLENGTH) &&
                HasParam(group, columnSet, Const.REBAR_PARAM_THROUGHLENGTH) &&
				HasParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_XLENGTH) &&
				HasParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_YLENGTH) &&
				HasParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_TOPNUM) &&
				HasParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_BOTTOMNUM) &&
				HasParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_BOTTOMX) &&
				HasParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_BOTTOMY)
				)
			{
                _app.SharedParametersFilename = currentFile;
                return true;
            }

            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SHAREDPARAM))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    SetParam(group, columnSet, Const.REBAR_PARAM_MAINREBARGROUP, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_LAYERTYPE, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_CUTOFFLENGTH, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_THROUGHLENGTH, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_XLENGTH, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_YLENGTH, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_TOPNUM, BuiltInParameterGroup.INVALID);
                    SetParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_BOTTOMNUM, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_BOTTOMX, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.REBAR_PARAM_SUBREBAR_BOTTOMY, BuiltInParameterGroup.INVALID);
				}
                t.Commit();
            }

            _app.SharedParametersFilename = currentFile;

            return true;
        }


		/// <summary>
		/// 部材図作成・更新処理に必要な共有パラメータ設定
		/// </summary>
		/// <returns></returns>
		public bool SetPcColumnPlanParam()
		{
			if (!OpenSharedParamFile(Const.SHAREDPARAM_GROUP_PCCOLUMNPLAN, out DefinitionGroup group, out string currentFile))
				return false;

			// カテゴリセット プロジェクト情報
			CategorySet projectInfoSet = _app.Create.NewCategorySet();
			projectInfoSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_ProjectInformation));
            CategorySet columnSet = _app.Create.NewCategorySet();
            columnSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_StructuralColumns));

            // 既にパラメータが設定済みか
            if (HasParam(group, projectInfoSet, Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG) &&
				HasParam(group, projectInfoSet, Const.PCCOLUMNPLAN_PARAM_APPROVEDIAGRAMFLAG) &&
				HasParam(group, columnSet, Const.PCCOLUMNPLAN_PARAM_PCCOLUMNPLANGROUP))
			{
				_app.SharedParametersFilename = currentFile;
				return true;
			}

			using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SHAREDPARAM))
			{
				if (t.Start() == TransactionStatus.Started)
				{
					SetParam(group, projectInfoSet, Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG, BuiltInParameterGroup.INVALID);
					SetParam(group, projectInfoSet, Const.PCCOLUMNPLAN_PARAM_APPROVEDIAGRAMFLAG, BuiltInParameterGroup.INVALID);
					SetParam(group, columnSet, Const.PCCOLUMNPLAN_PARAM_PCCOLUMNPLANGROUP, BuiltInParameterGroup.INVALID);
				}
				t.Commit();
			}

			_app.SharedParametersFilename = currentFile;

			return true;

		}

		bool OpenSharedParamFile(string groupName, out DefinitionGroup group, out string currentFile)
		{
			group = null;

			currentFile = _app.SharedParametersFilename;

			_app.SharedParametersFilename = System.IO.Path.Combine(FileManager.GetInstallFolderPath(), Const.SHAREDPARAM_FILENAME);

			DefinitionFile defFile = null;

			try
			{
				defFile = _app.OpenSharedParameterFile();
			}
			catch (Exception)
			{
				return false;
			}

			// グループ取得
			DefinitionGroups groups = defFile.Groups;
			group = groups.get_Item(groupName);
			if (group == null)
			{
				_app.SharedParametersFilename = currentFile;
				return false;
			}
			return true;
		}

		/// <summary>
		/// 指定パラメータを指定カテゴリセットで持っているか
		/// </summary>
		/// <param name="group"></param>
		/// <param name="set"></param>
		/// <param name="paramName"></param>
		/// <returns></returns>
		bool HasParam(DefinitionGroup group, CategorySet set, string paramName)
		{
			Definition param = group.Definitions.get_Item(paramName);
			if (param == null)
				return false;

			Binding binding = _doc.ParameterBindings.get_Item(param);

			// インスタンスバインディングでカテゴリがすべて同じか
			return (binding != null &&
				binding.GetType() == typeof(InstanceBinding) &&
				IsCategorySetSame((binding as InstanceBinding).Categories, set));
		}

		/// <summary>
		/// 2つのカテゴリセットが同じか
		/// </summary>
		/// <param name="set1"></param>
		/// <param name="set2"></param>
		/// <returns></returns>
		bool IsCategorySetSame(CategorySet set1, CategorySet set2)
		{
			if (set1.Size != set2.Size)
				return false;

			foreach (Category category1 in set1)
			{
				if (!set2.Contains(category1))
					return false;
			}
			return true;
		}

		/// <summary>
		/// パラメータセット
		/// </summary>
		/// <param name="group"></param>
		/// <param name="set"></param>
		/// <param name="paramName"></param>
		/// <param name="paramGroup"></param>
		/// <returns></returns>
		bool SetParam(DefinitionGroup group, CategorySet set, string paramName, BuiltInParameterGroup paramGroup)
		{
			Definition param = group.Definitions.get_Item(paramName);

			if (param == null)
				return false;

			bool bRet = true;

			Binding binding = _doc.ParameterBindings.get_Item(param);

			if (binding != null && binding.GetType() == typeof(InstanceBinding))
			{
				_doc.ParameterBindings.Remove(param);
				((InstanceBinding)binding).Categories = set;
			}
			else
				binding = _app.Create.NewInstanceBinding(set);

			bRet = _doc.ParameterBindings.Insert(param, binding, paramGroup);
			return bRet;
		}

	}
}
