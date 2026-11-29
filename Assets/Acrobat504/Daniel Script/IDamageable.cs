// 데미지를 받을 수 있는 대상이 공통으로 구현하는 인터페이스.
// 이 인터페이스를 구현한 컴포넌트는 종류에 상관없이 같은 방식으로 데미지를 전달할 수 있다.
public interface IDamageable
{
    // 데미지를 입는다. 실제로 체력을 어떻게 깎을지는 구현하는 쪽에서 결정한다.
    void TakeDamage(int damage);
}
