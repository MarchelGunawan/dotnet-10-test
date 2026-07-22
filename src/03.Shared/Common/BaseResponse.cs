using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TodoApi.Shared.Common
{
    public class BaseResponse
    {
        public BaseResponse(string responseCode, string responseMessage, object additionalInfo)
        {
            ResponseCode = responseCode;
            ResponseMessage = responseMessage;
            AdditionalInfo = additionalInfo;
        }

        public string ResponseCode { get; set; }
        public string ResponseMessage { get; set; }
        public object AdditionalInfo { get; set; }
    }
}
