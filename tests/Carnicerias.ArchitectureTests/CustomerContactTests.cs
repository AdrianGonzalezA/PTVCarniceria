using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class CustomerContactTests
{
 [Fact] public void ContactIsEditableAndDoesNotEnableCredit(){var c=new CustomerAccount(Guid.NewGuid(),"C-1","Juan Pérez");c.UpdateContact(" juan@example.com "," +54 351 1234567 ");Assert.Equal("juan@example.com",c.Email);Assert.Equal("+54 351 1234567",c.Phone);Assert.False(c.CreditEnabled);c.UpdateContact(null,null);Assert.Null(c.Email);Assert.Null(c.Phone);}
 [Fact] public void InvalidContactDoesNotPartiallyOverwriteExistingValues(){var c=new CustomerAccount(Guid.NewGuid(),"C-1","Juan");c.UpdateContact("a@example.com","3511234567");Assert.Throws<ArgumentException>(()=>c.UpdateContact("bad email","otro"));Assert.Equal("a@example.com",c.Email);Assert.Equal("3511234567",c.Phone);Assert.Throws<ArgumentException>(()=>c.UpdateContact("a@example.com","123\n456"));}
}
