using Autodesk.Revit.DB;

namespace FsrpcDiagram.ColumnMainRebarPlan
{
    class ColumnDimension
    {
        public double Top { get; set; }
        public double Btm { get; set; }
        public double Left { get; set; }
        public ReferenceArray Arr { get; set; }
        public DimensionType DimType { get; set; }

        public ColumnDimension()
        {
            Arr = new ReferenceArray();
        }

        public Dimension CreateDimension(Document doc, View view)
        {
            if (Arr.Size > 1)
            {
                Line line = Line.CreateBound(new XYZ(Left, 0, Btm), new XYZ(Left, 0, Top));
                Dimension dim = doc.Create.NewDimension(view, line, Arr);
                if (dim.GetTypeId() != DimType.Id)
                    dim.ChangeTypeId(DimType.Id);
                return dim;
            }
            return null;
        }
    }
}
