using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ImageProcess.utils
{
    public class JsonUtils
    {
        private static JavaScriptSerializer jss = new JavaScriptSerializer();

        public static string Serialize(Object obj)
        {
            return jss.Serialize(obj);
        }

        public static T Deserialize<T>(string json)
        {
            return jss.Deserialize<T>(json);
        }

    }
}
