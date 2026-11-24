// 몬스터 담당자의 체력 스크립트가 이 인터페이스를 구현하면
// 병사의 공격 로그뿐 아니라 실제 HP 감소도 연결된다.
public interface IGuardDamageable
{
    bool IsDead { get; }
    void TakePhysicalDamage(int damage);
}
