using Dapper;
using Microsoft.Data.Sqlite;

namespace EveOnline.Domain;

public class EveOnlineStaticDataRepository
{
    private SqliteConnection _eveOnlineDatabase;    
    
    public EveOnlineStaticDataRepository()
    {
        var connectionString = new SqliteConnectionStringBuilder();
        connectionString.DataSource = "./Assets/sde/evedata.sqlite";

        _eveOnlineDatabase = new SqliteConnection(connectionString.ToString());
    }

    public void GetIndustryActivity()
    {
        _eveOnlineDatabase.Query("""
         SELECT
             "Root Type Name",
             activityName,
             "Material Type Name",
             time AS "Total Activity Time",
             quantity AS "Required Quantity",
             "Industry Product Type Id",
             "Industry Product Quantity"
         FROM (
             SELECT
                 indAct.typeID,
                 indAct.activityID,
                 indAct.time,
                 ramAct.activityName,
                 rootType.typeName AS "Root Type Name",
                 indActMat.materialTypeID,
                 indActMat.quantity,
                 materialType.typeName AS "Material Type Name",
                 indActProd.productTypeID AS "Industry Product Type Id",
                 indActProd.quantity AS "Industry Product Quantity"
             FROM industryActivity indAct
             JOIN ramActivities ramAct
                 ON indAct.activityID = ramAct.activityID
             JOIN industryActivityMaterials indActMat
                 ON indAct.typeID = indActMat.typeID AND
                    indAct.activityID = indActMat.activityID
             JOIN invTypes rootType
                 ON indAct.typeID = rootType.typeID
             JOIN invTypes materialType
                 ON indActMat.materialTypeID = materialType.typeID
             JOIN industryActivityProducts indActProd
                 ON indAct.typeID = indActProd.typeID AND
                    indAct.activityID = indActProd.activityID
             WHERE indAct.typeID = 81922
         )
         GROUP BY typeID, activityID, materialTypeID;
        """);

    }
    
    
}