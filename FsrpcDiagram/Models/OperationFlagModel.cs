using System.Runtime.Serialization;

namespace FsrpcDiagram.Models
{

	[DataContract]
	public class OperationFlagModel
	{
		/// <summary>
		/// キープラン実行済みか否か
		/// </summary>
		bool _keyplan;
		[DataMember(Name = nameof(KeyPlan))]
		public bool KeyPlan
		{
			get { return _keyplan; }
			set { _keyplan = value; }
		}

		/// <summary>
		/// 柱脚高さ確認実行済みか否か
		/// </summary>
		bool _joincheck;
		[DataMember(Name = nameof(JoinCheck))]
		public bool JoinCheck
		{
			get { return _joincheck; }
			set { _joincheck = value; }
		}

		/// <summary>
		/// モデル変換実行済みか否か
		/// </summary>
		bool _convert;
		[DataMember(Name = nameof(Convert))]
		public bool Convert
		{
			get { return _convert; }
			set { _convert = value; }
		}

		/// <summary>
		/// 軸組図作成実行済みか否か
		/// </summary>
		bool _framingElevation;
		[DataMember(Name = nameof(FramingElevation))]
		public bool FramingElevation
		{
			get { return _framingElevation; }
			set { _framingElevation = value; }
		}

		/// <summary>
		/// プロジェクト設定済みか
		/// </summary>
		bool _projectSetting;
		[DataMember(Name = nameof(ProjectSetting))]
		public bool ProjectSetting
		{
			get { return _projectSetting; }
			set { _projectSetting = value; }
		}

		/// <summary>
		/// 主筋計画図作成実行済みか否か
		/// </summary>
		bool _mainRebar;
		[DataMember(Name = nameof(MainRebar))]
		public bool MainRebar
		{
			get { return _mainRebar; }
			set { _mainRebar = value; }
		}

		/// <summary>
		/// 先付部品登録済みか否か
		/// </summary>
		bool _registerAttach;
		[DataMember(Name = nameof(RegisterAttach))]
		public bool RegisterAttach
		{
			get { return _registerAttach; }
			set { _registerAttach = value; }
		}

		/// <summary>
		/// 先付部品編集済みか否か(1回以上)
		/// </summary>
		bool _editAttach;
		[DataMember(Name = nameof(EditAttach))]
		public bool EditAttach
		{
			get { return _editAttach; }
			set { _editAttach = value; }
		}

		/// <summary>
		/// 部材図作成・更新済みか否か(1回以上)
		/// </summary>
		bool _createPcColumnPlan;
		[DataMember(Name = nameof(CreatePcColumnPlan))]
		public bool CreatePcColumnPlan
		{
			get { return _createPcColumnPlan; }
			set { _createPcColumnPlan = value; }
		}

		/// <summary>
		/// 部材図作成・更新を最後に行った日時
		/// </summary>
		string _pcColumnPlanLastUpdated;
		[DataMember(Name = nameof(PcColumnPlanLastUpdated))]
		public string PcColumnPlanLastUpdated
		{
			get { return _pcColumnPlanLastUpdated; }
			set { _pcColumnPlanLastUpdated = value; }
		}

		/// <summary>
		///  耐風梁のインサートを自動配置済みか否か
		/// </summary>
		bool _setWindproofAttach;
		[DataMember(Name = nameof(SetWindproofAttach))]
		public bool SetWindproofAttach
		{
			get { return _setWindproofAttach; }
			set { _setWindproofAttach = value; }
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public OperationFlagModel()
		{
			KeyPlan = false;
			JoinCheck = false;
			Convert = false;
			FramingElevation = false;
			MainRebar = false;
			RegisterAttach = false;
			EditAttach = false;
			CreatePcColumnPlan = false;
			SetWindproofAttach = false;
		}
	}
}
