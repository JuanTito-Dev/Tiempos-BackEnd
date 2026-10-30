using LosTiempos.Domain.Entidades.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Services
{
    public class ServiceAuth
    {
        private readonly IHttpClientFactory _service;

        public ServiceAuth(IHttpClientFactory service)
        {
            _service = service;
        }  

    }


}
