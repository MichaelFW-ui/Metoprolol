
public class ActionCandidate
{
    public bool canDiscard;
    public bool canChiLow;
    public bool canChiMid;
    public bool canChiHigh;
    public bool canPon;
    public bool canDaiminkan;
    public bool canKakan;
    public bool canAnkan;
    public bool canRiichi;
    public bool canTsumoAgari;
    public bool canRonAgari;
    public bool canRyukyoku;
    public byte targetActor;

    public bool CanChi => canChiLow || canChiMid || canChiHigh;
    public bool CanKan => canDaiminkan || canKakan || canAnkan;
    public bool CanAgari => canTsumoAgari || canRonAgari;
    public bool CanPass => CanChi || canPon || canDaiminkan || canRonAgari;
    public bool CanShowButton => CanChi || canPon || CanKan || canRiichi || canTsumoAgari || canRonAgari || canRyukyoku;
    public bool CanAct => canDiscard || CanChi || canPon || CanKan || canRiichi || CanAgari || canRyukyoku;

    public override string ToString()
    {
        return $"[Discard: {canDiscard}, ChiLow: {canChiLow}, ChiMid: {canChiMid}, ChiHigh: {canChiHigh}, Pon: {canPon}, Daiminkan: {canDaiminkan}, Kakan: {canKakan}, Ankan: {canAnkan}, Riichi: {canRiichi}, Tsumo: {canTsumoAgari}, Ron: {canRonAgari}, Ryukyoku: {canRyukyoku}, Actor: {targetActor}]";
    }
}