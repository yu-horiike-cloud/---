using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace FsrpcDiagram.Models
{
    class LevelJointModel
	{
		public Level ExistLevel;

		public Level BeamTopLevel;

		public List<ColumnGirderJointModel> JointModelList;

		public LevelJointModel(Level existLevel, Level beamTopLevel, List<ColumnGirderJointModel> list)
		{
			ExistLevel = existLevel;
			BeamTopLevel = beamTopLevel == null ? existLevel: beamTopLevel;
			JointModelList = list;
		}
	}
}
