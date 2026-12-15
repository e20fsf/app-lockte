using Lockte.Web.Accounts;
using Microsoft.AspNetCore.Http;

namespace Lockte.Web.Tests;

public sealed class StaleAccountFormTests
{
    [Fact]
    public void A_stale_login_form_goes_back_to_login_with_a_notice()
        => Assert.Equal("/Account/Login?reason=expired", StaleAccountForm.RedirectFor(new PathString("/Account/Login"), signedIn: false));

    [Fact]
    public void A_stale_login_form_of_a_user_already_signed_in_goes_to_their_start_page()
        => Assert.Equal(AccountsRegistration.HomeEndpoint, StaleAccountForm.RedirectFor(new PathString("/account/login"), signedIn: true));

    [Fact]
    public void A_stale_change_password_form_reloads_its_page()
        => Assert.Equal("/Account/ChangePassword", StaleAccountForm.RedirectFor(new PathString("/Account/ChangePassword"), signedIn: true));

    [Theory]
    [InlineData("/Account/Logout")]
    [InlineData("/Account/KeepAlive")]
    [InlineData("/order/production/report/D")]
    public void Other_posts_are_left_alone(string path)
        => Assert.Null(StaleAccountForm.RedirectFor(new PathString(path), signedIn: true));
}
