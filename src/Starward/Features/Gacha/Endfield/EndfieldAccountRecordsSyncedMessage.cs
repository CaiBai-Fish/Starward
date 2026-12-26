namespace Starward.Features.Gacha.Endfield;


/// <summary>
/// 终末地账号记录同步完成后发送，供已打开的账号记录页面重新读取本地数据。
/// </summary>
internal sealed record EndfieldAccountRecordsSyncedMessage(string AccountKey);
