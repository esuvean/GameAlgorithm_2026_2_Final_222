namespace DigRich
{
    /// <summary>
    /// 고용한 일꾼 한 명 (조수).
    /// 평소에는 가운데 바위를 같이 때리고, 「광맥 러시」 이벤트 때는 벽 광석을 골라서 캡니다.
    /// 종족·직업은 10강 시너지 계산에 쓰입니다.
    /// </summary>
    public sealed class Worker
    {
        public string CrewName;
        public CrewRace Race;
        public CrewJob Job;
        public int Wage;
        public float BasePower = 1f;
        public float Speed = 1f;        // 초당 타격 횟수
        public float Timer;
    }
}
