using Aquasoft.DataModeler.EntityDataModel;

namespace EdmEFGenerator
{
    public class EdmLoader
    {
        public DataModel Load(string fileName)
        {

            var store = new Microsoft.VisualStudio.Modeling.Store();
            store.LoadDomainModels(new Type[] {
                            //typeof(Microsoft.VisualStudio.Modeling.Diagrams.CoreDesignSurfaceDomainModel),
                            typeof(EntityDataModelDomainModel)
                        });
            using (var t = store.TransactionManager.BeginTransaction("Load BEM"))
            {
                DataModel bm = EntityDataModelSerializationHelper.Instance.LoadModel(store, fileName, null, null, null);
                t.Commit();
                return bm;
            }
        }
    }

}