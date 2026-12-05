
using AqLife.Application.Account;
using AqLife.Infrastructure.Persistence;
using AqLife.Web.Services;
using AqLife.Shared.Tools;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AqLife.Web.Controllers
{
    [ApiController, Route("[controller]"), Authorize]
    public class AccountController(IMediator mediator, AppStorage storage, MfaLoginService mfaLoginService) : ControllerBase
    {
        private Guid UserId => User.TryGetAccountId() ?? throw new ArgumentNullException("无法识别的ID");

        [HttpGet, AllowAnonymous, EndpointDescription("返回一个有效的账户,可能为 null")]
        public async Task<AccountDto?> GetValid(CancellationToken ct)
        => await mediator.Send(new AccountQuery(), ct);

        [HttpPost, AllowAnonymous, EndpointDescription("注册账户成功后返回唯一登录账户名")]
        public async Task<string> AddAccount(CreateAccountCommand command, CancellationToken ct)
        => await mediator.Send(command, ct);

        [HttpPost("login"), AllowAnonymous, EndpointDescription("验证密码；启用 MFA 时返回短时 Challenge，否则返回 AqLife JWT")]
        public async Task<ActionResult<AuthLoginResponse>> Login(LoginCommand command, CancellationToken ct)
        {
            await mediator.Send(command, ct);
            var account = await storage.Accounts
                .SingleOrDefaultAsync(item => item.LoginName == command.AccountName && item.IsValid, ct);
            if (account is null)
                return Unauthorized();

            return Ok(await mfaLoginService.CreateAsync(account, ct));
        }


        [HttpPatch("avatar"), EndpointDescription("发送一个图像用以更新账户头像,返回 Guid")]
        public async Task<string> UpdateAvatar(IFormFile avatar, CancellationToken ct)
            => await mediator.Send(new UpdateAccountAvatarCommand( UserId , avatar), ct);
        [HttpPatch("profile"), EndpointDescription("更新账户信息(包含公开名称,BIO);返回账户ID")]
        public async Task<string> UpdateProfile(AccountProfile info, CancellationToken ct)
            => await mediator.Send(new UpdateAccountProfileCommand( UserId, Name: info.Name, Desc: info.Desc), ct);
        [HttpPatch("pwd")]
        public async Task<string> UpdatePassword(UpdatePwdCommand updatePwd, CancellationToken ct)
            => await mediator.Send(new UpdatePasswordCommand( UserId , updatePwd.OldPassword,updatePwd.NewPassword),ct);
        [HttpPut("subscriptions"), EndpointDescription("更新账户个人主页列表,返回账户ID")]
        public async Task<string> UpdateSubscriptions(IEnumerable<SubscriptionDto> dtos, CancellationToken ct)
            => await mediator.Send(new UpdateAccountSubscriptionsCommand( UserId, dtos), ct);

        [HttpDelete, EndpointDescription("删除指定ID的账户,无返回")]
        public async Task DeleteAccount(CancellationToken ct)
            => await mediator.Send(new DeleteAccountCommand( UserId), ct);
    }
}
