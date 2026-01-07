using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Reverie.Services;

namespace Reverie.Services
{
    public class SimpleAuthStateProvider : AuthenticationStateProvider
    {
        private readonly AuthService _authService;

        public SimpleAuthStateProvider(AuthService authService)
        {
            _authService = authService;
            _authService.OnAuthStateChanged += NotifyAuthenticationStateChanged;
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var user = _authService.CurrentUser;
            ClaimsPrincipal principal;

            if (user != null)
            {
                var identity = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
                }, "apiauth");
                principal = new ClaimsPrincipal(identity);
            }
            else
            {
                principal = new ClaimsPrincipal(new ClaimsIdentity());
            }

            return Task.FromResult(new AuthenticationState(principal));
        }

        public void NotifyAuthenticationStateChanged()
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }
}
