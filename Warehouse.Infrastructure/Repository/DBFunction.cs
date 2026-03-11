using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class DBFunction:DBGetway
    {
        

        public static string GetUpdateEntitiesString(string entities)
        {
            var fields = entities.Split(',').Select(field => field.Trim());
            var updateFields = fields.Select(field => $"{field}=@{field}").ToArray();
            return string.Join(",", updateFields);
        }
        public static string ConvertDate(string date)
        {
            if (DateTime.TryParse(date, out DateTime parsedDate))
            {
                string formattedDate = parsedDate.ToString("yyyyMMdd"); // Convert to YYYYMMDD format
                return formattedDate;
            }
            else
            {
                return "Invalid date format. Use 'yyyy-MM-dd'.";
            }
        }

        public static string IpAddress()
        {

            var ipAddress = Dns.GetHostEntry(Dns.GetHostName()).AddressList
                                .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
            if (ipAddress != null)
            {
                return ipAddress.ToString();
            }
            else
            {
                return "No IP address found";
            }
        }
        //public static string GetLocalIPAddress()
        //{


        //    var forwardedHeader = _httpContextAccessor.HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        //    if (!string.IsNullOrEmpty(forwardedHeader))
        //    {
        //        return forwardedHeader.Split(',').First().Trim();
        //    }


        //    return _httpContextAccessor.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP address not available";
        //}

        //public static string UserPc()
        //{

        //    var ipAddress = _httpContextAccessor.HttpContext.Connection.RemoteIpAddress;

        //    if (ipAddress == null)
        //    {
        //        return "IP address not available";
        //    }

        //    var hostEntry = Dns.GetHostEntry(ipAddress);

        //    return hostEntry.HostName;
        //}
        //public static string GetUserIpAddress()
        //{
        //    var ipAddress = _httpContextAccessor.HttpContext.Connection.RemoteIpAddress.ToString();
        //    return ipAddress;
        //}   
    }
}
