using System;
using System.Collections.Generic;
using System.Text;

namespace Warehouse.Infrastructure.Data
{

    
        public class DBGetway
        {
            //private static readonly string DbName = @"DB_Pragati_POS2";
            private static readonly string DbName = @"WareFlow";
            private static readonly string UserConnectionString = @"Server=TOWHID-IT;Database=FairPOS;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True; Pooling=true;Max Pool Size=200;Min Pool Size=5;";
        private static readonly string TestConnectionString = $@"Data Source=TOWHID-IT;Initial Catalog={DbName};Trusted_Connection=True;TrustServerCertificate=True; Pooling=true;Max Pool Size=200;Min Pool Size=5;";

            //private static readonly string ProdConnectionString = $@"Data Source=192.168.1.119;Initial Catalog={DbName};User ID=report;Password=ped@134;TrustServerCertificate=True;MultipleActiveResultSets=True;Pooling=true;Max Pool Size=200;Min Pool Size=5;";

            public static string GetUSERSQLConnection()
            {
                return UserConnectionString;
            }
            public static string GetDbName()
            {
                return DbName;
            }
            public static string GetProdSQLConnection()
            {
                return TestConnectionString;
                //return ProdConnectionString;
            }
        }
    }

