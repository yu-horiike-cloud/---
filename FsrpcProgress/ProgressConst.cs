namespace FsrpcProgress
{
    public static class ProgressConst
    {

        /// <summary>
        /// ファイル名称
        /// </summary>
        public static string CANCELFILE_NAME = "$cancelled";
        public static string ENDFILE_NAME = "$end";

        public enum COMMANDLINE
        {
            TYPE = 0,
            FOLDER = 1,
            NUM
        }

        public enum OPERATIONTYPE
        {
            COLUMNKEYPLAN = 0,          // 柱キープラン作成
            CONVERTMODEL = 1,           // モデル変換
            FRAMINGELEVATION = 2,       // 軸組図作成
            COLUMNMAINREBARPLAN = 3,    // 主筋計画図
            PCCOLUMNPLANCREATE = 4,     // 部材図作成
            PCCOLUMNPLANUPDATE = 5,     // 部材図更新
            JOINCHECKCOLUMN = 6,        // 柱脚高さ確認
            WINDPROOFBEAMINSERT = 7,    // 耐風梁INS配置
            PREPAREINADVANCE = 8,       // 事前準備
            ESTIMATIONMEMOEXPORT = 9,   // 部材図情報出力
            DEGITALCHECK = 10,          // デジタルチェック
        }

        /// <summary>
        /// プログレスバーのメインタイプのサイズ
        /// </summary>
        public static int[] PROGRESS_MAIN_SIZE =
        {
            (int)KEYPLAN_SUBTYPE.SIZE,              // 柱キープラン作成
            (int)CONVERTMODEL_SUBTYPE.SIZE,         // モデル変換
            (int)FRAMINGELEVATION_SUBTYPE.SIZE,     // 軸組図作成
            (int)COLUMNMAINREBAR_SUBTYPE.SIZE,      // 主筋計画図
            (int)PCCOLUMNPLANCREATE_SUBTYPE.SIZE,   // 部材図作成
            (int)PCCOLUMNPLANUPDATE_SUBTYPE.SIZE,   // 部材図更新
            (int)JOINCHECKMODEL_SUBTYPE.SIZE,       // 柱脚高さ確認
            (int)WINDPROOFBEAM_SUBTYPE.SIZE,        // 耐風梁INS配置
            (int)PREPAREINADVANCE_SUBTYPE.SIZE,     // 事前準備
            (int)ESTIMATIONMEMOEXPORT_SUBTYPE.SIZE, // 部材図情報出力
            (int)DEGITALCHECK_SUBTYPE.SIZE,         // デジタルチェック
        };

        /// <summary>
        /// プログレスバーの最初サブタイプのサイズ
        /// </summary>
        public static int[] PROGRESS_SUB_FIRST_SIZE =
        {
            (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.SIZE,             // 柱キープラン作成
            1,		// dummy                                        // モデル変換
			1,		// dummy                                        // 軸組図作成
            (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.SIZE,         // 主筋計画図
            1,		// dummy                                        // 部材図作成
            (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.SIZE,   // 部材図更新
            1,		// dummy                                        // 柱脚高さ確認
            1,		// dummy                                        // 耐風梁INS配置
            1,		// dummy                                        // 事前準備
            1,		// dummy                                        // 部材図情報出力
            1,      // dummy                                        // デジタルチェック
        };


        #region　キープラン
        public enum KEYPLAN_SUBTYPE
        {
            DESIGNMODEL = 0,
            SETTING,
            VIEW,
            SHEET,
            DIMENSION,
            SIZE,
        }

        public enum KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE
        {
            OPEN = 0,
            GET = 1,
            CLOSE = 2,
            SIZE = 3
        };

        public enum KEYPLAN_SUBTYPE_SETTING_TYPE
        {
            SETTING = 0,
            PROJECTSETTING = 1,
            SHAREDPARAM,
            VIETEMPLATE,
            COLUMNFAMILY,
            TAGFAMILY,
            MARKTAGFAMILY,
            TITLEBLOCK,
            SIZE,
        }
        #endregion

        #region 柱脚高さ確認
        public enum JOINCHECKMODEL_SUBTYPE
        {
            GETTARGETELEMENT = 0,
            JOINCHECK = 1,
            SIZE,
        }
        #endregion

        #region モデル変換

        public enum CONVERTMODEL_SUBTYPE
        {
            BEAMTOPLEVEL = 0,
            PLACEDIAPHRAGM,
            SIZE,
        }
        #endregion

        #region 軸組図
        public enum FRAMINGELEVATION_SUBTYPE
        {
            SETTING = 0,
            VIEW,
            SHEET,
            COLUMNDIMENSION,
            SIZE,
        }

        public enum FRAMINGELEVATION_SUBTYPE_SETTING_TYPE
        {
            SETTING = 0,
            ELEMENT,
            VIEWTEMPLATE,
            COLUMNTAGFAMILY,
            TITLEBLOCK,
            SLABOFFSETTAGFAMILY,
            SIZE,
        }
        #endregion

        #region 主筋計画図
        public enum COLUMNMAINREBAR_SUBTYPE
        {
            SETTING = 0,    // 設定・準備
            GROUPING,       // グルーピング
            SHEET,          // シート作成
            SIZE,
        }

        public enum COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE
        {
            SHAREDPARAM = 0,
            VIEWTEMPLATE,
            FAMILYSYMBOL,
            SIZE,
        }
        #endregion 主筋計画図

        #region 部材図作成

        public enum PCCOLUMNPLANCREATE_SUBTYPE
        {
            TEMPLATE = 0,
            CREATE,
            SIZE
        }



        #endregion 部材図作成

        #region 部材図更新

        public enum PCCOLUMNPLANUPDATE_SUBTYPE
        {
            REGROUPING = 0,
            UPDATE,
            SIZE
        }

        public enum PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE
        {
            FIND_MODIFIEDCOLUMNS = 0,
            COMBINE,
            DIVIDE,
            SIZE,
        }

        #endregion 部材図更新

        #region 耐風梁のインサート自動配置

        public enum WINDPROOFBEAM_SUBTYPE
        {
            DELETE_WINDPROOFINSERT = 0,
            CHECKANDGETINFO_WINDPROOFINSERT,
            PLACE_WINDPROOFINSERT,
            STORAGE_WINDPROOFINSERT,
            SIZE,
        }
        #endregion

        #region 事前準備
        public enum PREPAREINADVANCE_SUBTYPE
        {
            UPDATE_VAL,
            SIZE,
        }
        #endregion 事前準備

        #region 部材図情報出力
        public enum ESTIMATIONMEMOEXPORT_SUBTYPE
        { 
            GET_EXPORT_DATA,
            EXPORT_ESTIMATIONMEMO,
            SIZE,
        }
        #endregion 部材図情報出力

        #region デジタルチェック
        public enum DEGITALCHECK_SUBTYPE
        { 
            PARAMETER,
            CHECKDATE_VAL,
            COMPARE_VAL,
            OUTPUT_VAL,
            SIZE,
        }

        public enum DEGITALCHECK_SUBTYPE_DESIGNMODEL_TYPE
        {
            OPEN = 0,
            GET = 1,
            SET = 2,
            CLOSE = 3,
            SIZE = 4
        };
        #endregion デジタルチェック
    }
}
