using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public class TerminalActivationPolicyTests
{
 [Fact] public void CodesAreRandomScopedAndNotPrintedByRecord()
 {var a=TerminalActivationCode.Issue("PILOTO");var b=TerminalActivationCode.Issue("PILOTO");Assert.NotEqual(a.Value,b.Value);Assert.Equal("PILOTO",TerminalActivationCode.Company(a.Value));Assert.Equal(64,a.Hash.Length);Assert.DoesNotContain(a.Value,a.ToString());}
 [Theory][InlineData("../X.abc")][InlineData("piloto.abc")][InlineData("PILOTO.short")][InlineData("")]
 public void InvalidCodesAreRejected(string code)=>Assert.Throws<ArgumentException>(()=>TerminalActivationCode.Company(code));
 [Fact] public void ClaimIsBoundToOneInstallationAndRecentReplay()
 {var now=DateTimeOffset.UtcNow;var id=Guid.NewGuid();Assert.True(TerminalActivationCode.CanReplay(id,"proof",now,id,"proof",now.AddHours(23)));Assert.False(TerminalActivationCode.CanReplay(id,"proof",now,Guid.NewGuid(),"proof",now));Assert.False(TerminalActivationCode.CanReplay(id,"proof",now,id,"other",now));Assert.False(TerminalActivationCode.CanReplay(id,"proof",now,id,"proof",now.AddHours(25)));}
}
