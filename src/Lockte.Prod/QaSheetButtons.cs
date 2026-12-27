namespace Lockte.Prod;

/// <summary>A button of a model as the legacy form laid it out: its caption, the spec (report) it prints, and the block it stands in (อัดผ้าเบรค has ผ้าเบรค and ดิสเบรค).</summary>
public sealed record QaSheetButton(string Caption, string SpecName, string? Section = null);

/// <summary>A button to show: the caption and the spec it prints.</summary>
public sealed record QaSheetButtonView(string Caption, QaSpecSummary Spec, string? Section);

/// <summary>
/// ปุ่มรุ่นของฟอร์มพิมพ์ใบตรวจ QA (UAT-45, #442): the buttons of <c>P_REP6ไดคาสท์</c>, <c>P_REP6ตกแต่ง</c>, <c>P_REP6อัดผ้าเบรค</c>, <c>P_REP6ประกอบ</c>, <c>P_REP6ผ้าคลัทช์</c> and <c>ตรวจสอบพิมพ์</c> in the order they stand on the form
/// (row by row, left to right) with their captions. Some buttons print the sheet of another model — XL078 and 043 print C100's, BELL, MATE U and SPARK115I print RX100's — as the legacy did.
/// A spec of the department that no button names (one the QA added later) gets a button of its own after these, by name.
/// </summary>
public static class QaSheetButtons
{
    private static QaSheetButton[] Production(string group) =>
    [
        new("029", group + "029"), new("052", group + "052"), new("061", group + "061"), new("063", group + "063"),
        new("147", group + "147"), new("168", group + "168"), new("233", group + "233"), new("A100,GTO R", group + "A100"),
        new("AR125", group + "AR125"), new("C100,WAVE", group + "C100"), new("C100 DAS", group + "C100 DAS"), new("CLICK,016", group + "CLICK"),
        new("DT100,105", group + "DT100"), new("JOG", group + "JOG"), new("K125", group + "K125"), new("NH50,SS50,098,048", group + "NH50"),
        new("NOUVO", group + "NOUVO"), new("RX100", group + "RX100"), new("SPACY,310", group + "SPACY"), new("TACT", group + "TACT"),
        new("TS100,GTOF", group + "TS100"), new("V100", group + "V100"), new("WING", group + "WING"), new("XL078,078", group + "C100"),
        new("043", group + "C100"), new("BELL,200", group + "RX100"), new("MATE U,087", group + "RX100"), new("KAZE", group + "KAZE"),
        new("068", group + "068"), new("ATTILA", group + "ATTILA"), new("143", group + "143"), new("SPARK115I", group + "RX100"),
    ];

    private const string Pad = "ผ้าเบรค";
    private const string Disc = "ดิสเบรค";

    private static readonly QaSheetButton[] Press =
    [
        new("TS100", "อัดผ้าเบรคTS100", Pad), new("DT100", "อัดผ้าเบรคDT100", Pad), new("NOUVO", "อัดผ้าเบรคNOUVO", Pad), new("A100,GTO R", "อัดผ้าเบรคA100", Pad),
        new("K125", "อัดผ้าเบรคK125", Pad), new("WING", "อัดผ้าเบรคWING", Pad), new("NH50,SS50", "อัดผ้าเบรคSS50", Pad), new("SPACY", "อัดผ้าเบรคSPACY", Pad),
        new("CLICK", "อัดผ้าเบรคCLICK", Pad),
        new("WAVE", "อัดผ้าเบรคWAVE", Pad), new("C100,C100 DAS", "อัดผ้าเบรคC100", Pad), new("JOG", "อัดผ้าเบรคJOG", Pad), new("233", "อัดผ้าเบรค233", Pad),
        new("TACT,143", "อัดผ้าเบรคTACT", Pad), new("V100", "อัดผ้าเบรคV100", Pad), new("KAZE", "อัดผ้าเบรคKAZE", Pad), new("ATTILA", "อัดผ้าเบรคATTILA", Pad),
        new("068", "อัดผ้าเบรค068", Pad),
        new("AKIRA F", "อัดดิสเบรคAKIRA'F", Disc), new("AKIRA R", "อัดดิสเบรคAKIRA'R", Disc), new("AR125", "อัดดิสเบรคAR125", Disc), new("BELLE R", "อัดดิสเบรคBELLE R", Disc),
        new("CLICK", "อัดดิสเบรคCLICK", Disc), new("COSMO", "อัดดิสเบรคCOSMO", Disc), new("DIO", "อัดดิสเบรคDIO", Disc), new("FD0080", "อัดดิสเบรคFD0080", Disc),
        new("FD0223", "อัดดิสเบรคFD0223", Disc), new("KR F", "อัดดิสเบรคKR F", Disc), new("KR R", "อัดดิสเบรคKR R", Disc), new("LP204", "อัดดิสเบรคLP204", Disc),
        new("LP218", "อัดดิสเบรคLP218", Disc), new("LP305", "อัดดิสเบรคLP305", Disc),
        new("LP401", "อัดดิสเบรคLP401", Disc), new("LP402", "อัดดิสเบรคLP402", Disc), new("LP817", "อัดดิสเบรคLP817", Disc), new("MIO", "อัดดิสเบรคMIO", Disc),
        new("NOVA", "อัดดิสเบรคNOVA", Disc), new("NSR", "อัดดิสเบรคNSR", Disc), new("RGV", "อัดดิสเบรคRGV", Disc), new("SONIC", "อัดดิสเบรคSONIC", Disc),
        new("SPARK135", "อัดดิสเบรคSPARK135", Disc), new("TIARA F", "อัดดิสเบรคTIARA F", Disc), new("TORNADO", "อัดดิสเบรคTORNADO", Disc), new("TZM F", "อัดดิสเบรคTZM F", Disc),
        new("TZM R", "อัดดิสเบรคTZM R", Disc), new("VICTOR", "อัดดิสเบรคVICTOR", Disc),
        new("VR150", "อัดดิสเบรคVR150", Disc), new("WAVE", "อัดดิสเบรคWAVE", Disc), new("XLR250", "อัดดิสเบรคXLR250", Disc), new("ICON", "อัดดิสเบรคICON", Disc),
        new("CLICKI", "อัดดิสเบรคCLICKI", Disc), new("CZI", "อัดดิสเบรคCZI", Disc), new("KSR", "อัดดิสเบรคKSR", Disc), new("PCX", "อัดดิสเบรคPCX", Disc),
        new("CBR150I", "อัดดิสเบรคCBR 150 I", Disc), new("CBR250F", "อัดดิสเบรคCBR 250 F", Disc), new("CBR250R", "อัดดิสเบรคCBR 250 R", Disc),
    ];

    // ประกอบ and ผ้าคลัทช์ (26/12/2569): many buttons print the sheet of another model, and the users want every button back.
    private static readonly QaSheetButton[] Assembly =
    [
        new("052", "ประกอบ052"), new("061", "ประกอบA100"), new("147", "ประกอบAR125"), new("233", "ประกอบ233"),
        new("A100,GTOR", "ประกอบA100"), new("AR125", "ประกอบAR125"), new("C100,WAVE", "ประกอบA100"), new("C100 DAS", "ประกอบC100 DAS"),
        new("CLICK", "ประกอบAR125"), new("DT100", "ประกอบAR125"), new("JOG", "ประกอบNH50"), new("K125", "ประกอบK125"),
        new("NH50,SS50", "ประกอบNH50"), new("NOUVO", "ประกอบAR125"), new("RX100,MATE U", "ประกอบA100"), new("SPACY", "ประกอบAR125"),
        new("TACT,143", "ประกอบTACT"), new("TS100,GTOF", "ประกอบAR125"), new("V100", "ประกอบA100"), new("WING", "ประกอบAR125"),
        new("XL078,078", "ประกอบA100"), new("KAZE", "ประกอบA100"), new("ATTILA", "ประกอบAR125"), new("C100 NAO", "ประกอบC100 NAO"),
        new("NOUVO A,CLICK A,TS100 A", "ประกอบNOUVO A"), new("ONZX", "ประกอบA100"), new("068", "ประกอบ068"),
    ];

    private static readonly QaSheetButton[] Clutch =
    [
        new("AKIRA'F", "ดิสเบรคหลังผ่าร่องAKIRA'F", "ดิสเบรคหลังผ่าร่อง"), new("AKIRA'R", "ดิสเบรคหลังผ่าร่องAKIRA'R", "ดิสเบรคหลังผ่าร่อง"), new("AR125", "ดิสเบรคหลังผ่าร่องAR125", "ดิสเบรคหลังผ่าร่อง"), new("BELLE R", "ดิสเบรคหลังผ่าร่องBELLE R", "ดิสเบรคหลังผ่าร่อง"),
        new("CLICK", "ดิสเบรคหลังผ่าร่องCLICK", "ดิสเบรคหลังผ่าร่อง"), new("COSMO", "ดิสเบรคหลังผ่าร่องCOSMO", "ดิสเบรคหลังผ่าร่อง"), new("DIO", "ดิสเบรคหลังผ่าร่องDIO", "ดิสเบรคหลังผ่าร่อง"), new("FD0080", "ดิสเบรคหลังผ่าร่องFD0080", "ดิสเบรคหลังผ่าร่อง"),
        new("FD0223", "ดิสเบรคหลังผ่าร่องFD0223", "ดิสเบรคหลังผ่าร่อง"), new("KR'F", "ดิสเบรคหลังผ่าร่องKR'F", "ดิสเบรคหลังผ่าร่อง"), new("KR'R", "ดิสเบรคหลังผ่าร่องKR'R", "ดิสเบรคหลังผ่าร่อง"), new("LP204", "ดิสเบรคหลังผ่าร่องLP204", "ดิสเบรคหลังผ่าร่อง"),
        new("LP218", "ดิสเบรคหลังผ่าร่องLP218", "ดิสเบรคหลังผ่าร่อง"), new("LP305", "ดิสเบรคหลังผ่าร่องLP305", "ดิสเบรคหลังผ่าร่อง"), new("LP401", "ดิสเบรคหลังผ่าร่องLP401", "ดิสเบรคหลังผ่าร่อง"), new("LP402", "ดิสเบรคหลังผ่าร่องLP402", "ดิสเบรคหลังผ่าร่อง"),
        new("LP817", "ดิสเบรคหลังผ่าร่องLP817", "ดิสเบรคหลังผ่าร่อง"), new("MIO", "ดิสเบรคหลังผ่าร่องMIO", "ดิสเบรคหลังผ่าร่อง"), new("NOVA", "ดิสเบรคหลังผ่าร่องNOVA", "ดิสเบรคหลังผ่าร่อง"), new("NSR", "ดิสเบรคหลังผ่าร่องNSR", "ดิสเบรคหลังผ่าร่อง"),
        new("RGV", "ดิสเบรคหลังผ่าร่องRGV", "ดิสเบรคหลังผ่าร่อง"), new("SONIC", "ดิสเบรคหลังผ่าร่องSONIC", "ดิสเบรคหลังผ่าร่อง"), new("TIARA'F", "ดิสเบรคหลังผ่าร่องTIARA'F", "ดิสเบรคหลังผ่าร่อง"), new("TORNADO", "ดิสเบรคหลังผ่าร่องTORNADO", "ดิสเบรคหลังผ่าร่อง"),
        new("TZM'F", "ดิสเบรคหลังผ่าร่องTZM'F", "ดิสเบรคหลังผ่าร่อง"), new("TZM'R", "ดิสเบรคหลังผ่าร่องTZM'R", "ดิสเบรคหลังผ่าร่อง"), new("VICTOR", "ดิสเบรคหลังผ่าร่องVICTOR", "ดิสเบรคหลังผ่าร่อง"), new("VR150", "ดิสเบรคหลังผ่าร่องVR150", "ดิสเบรคหลังผ่าร่อง"),
        new("WAVE", "ดิสเบรคหลังผ่าร่องWAVE", "ดิสเบรคหลังผ่าร่อง"), new("XLR250", "ดิสเบรคหลังผ่าร่องXLR250", "ดิสเบรคหลังผ่าร่อง"), new("SPARK135", "ดิสเบรคหลังผ่าร่องSPARK135", "ดิสเบรคหลังผ่าร่อง"), new("ICON", "ดิสเบรคหลังผ่าร่องICON", "ดิสเบรคหลังผ่าร่อง"),
        new("CLIKCI", "ดิสเบรคหลังผ่าร่องCLICKI", "ดิสเบรคหลังผ่าร่อง"), new("CZI", "ดิสเบรคหลังผ่าร่องCZI", "ดิสเบรคหลังผ่าร่อง"), new("KSR", "ดิสเบรคหลังผ่าร่องKSR", "ดิสเบรคหลังผ่าร่อง"), new("PCX", "ดิสเบรคหลังผ่าร่องPCX", "ดิสเบรคหลังผ่าร่อง"),
        new("CBR150I", "ดิสเบรคหลังผ่าร่องCBR 150 I", "ดิสเบรคหลังผ่าร่อง"), new("CBR250F", "ดิสเบรคหลังผ่าร่องCBR 250 F", "ดิสเบรคหลังผ่าร่อง"), new("CBR250R", "ดิสเบรคหลังผ่าร่องCBR 250 R", "ดิสเบรคหลังผ่าร่อง"), new("CBR250I", "ดิสเบรคหลังผ่าร่องCBR 250 I-ABS'F", "ดิสเบรคหลังผ่าร่อง"),
        new("4POT", "ดิสเบรคหลังผ่าร่อง4POT", "ดิสเบรคหลังผ่าร่อง"), new("2POT", "ดิสเบรคหลังผ่าร่อง2POT", "ดิสเบรคหลังผ่าร่อง"), new("VESPA", "ดิสเบรคหลังผ่าร่องVESPA", "ดิสเบรคหลังผ่าร่อง"), new("NT09, FZ FR", "ดิสเบรคหลังผ่าร่องNT09,FZ FR", "ดิสเบรคหลังผ่าร่อง"),
        new("S4 99 UP FR", "ดิสเบรคหลังผ่าร่องS4 99 UP FR", "ดิสเบรคหลังผ่าร่อง"), new("S4 99 UP RR", "ดิสเบรคหลังผ่าร่องS4 99 UP RR", "ดิสเบรคหลังผ่าร่อง"), new("STALLIONS CAFE RR", "ดิสเบรคหลังผ่าร่องSTALLIONS CAFE RR", "ดิสเบรคหลังผ่าร่อง"), new("R108-14UPRR", "ดิสเบรคหลังผ่าร่องR1 08-14 UP RR", "ดิสเบรคหลังผ่าร่อง"),
        new("S4 92-97 FR", "ดิสเบรคหลังผ่าร่องCBR250 F", "ดิสเบรคหลังผ่าร่อง"), new("NINJA 650", "ดิสเบรคหลังผ่าร่องNINJA 650", "ดิสเบรคหลังผ่าร่อง"), new("S4 97 UP RR", "ดิสเบรคหลังผ่าร่องS4 97 UP RR", "ดิสเบรคหลังผ่าร่อง"), new("S4 92-97 RR", "ดิสเบรคหลังผ่าร่องS4 92-97 RR", "ดิสเบรคหลังผ่าร่อง"),
        new("DRONE'F", "ดิสเบรคหลังผ่าร่องDRONE'F", "ดิสเบรคหลังผ่าร่อง"), new("GRAND FILANO", "ดิสเบรคหลังผ่าร่องGRAND FILANO", "ดิสเบรคหลังผ่าร่อง"), new("SCOOPY-I NEW", "ดิสเบรคหลังผ่าร่องSCOOPY-I NEW", "ดิสเบรคหลังผ่าร่อง"), new("GTS'F", "ดิสเบรคหลังผ่าร่องGTS'F", "ดิสเบรคหลังผ่าร่อง"),
        new("GTS'R", "ดิสเบรคหลังผ่าร่องGTS'R", "ดิสเบรคหลังผ่าร่อง"), new("C70#1", "คลัทช์หลังอัดขึ้นรูปC70#1", "คลัทช์หลังอัดขึ้นรูป"), new("C70#2", "คลัทช์หลังอัดขึ้นรูปC70#2", "คลัทช์หลังอัดขึ้นรูป"), new("FR80", "คลัทช์หลังอัดขึ้นรูปFR80", "คลัทช์หลังอัดขึ้นรูป"),
        new("GTO", "คลัทช์หลังอัดขึ้นรูปGTO", "คลัทช์หลังอัดขึ้นรูป"), new("Y80", "คลัทช์หลังอัดขึ้นรูปY80", "คลัทช์หลังอัดขึ้นรูป"), new("C70#MR2", "คลัทช์หลังอัดขึ้นรูปC70#MR2", "คลัทช์หลังอัดขึ้นรูป"), new("A100", "คลัทช์หลังอัดขึ้นรูปA100", "คลัทช์หลังอัดขึ้นรูป"),
        new("CB100", "คลัทช์หลังอัดขึ้นรูปCB100", "คลัทช์หลังอัดขึ้นรูป"), new("KR150", "คลัทช์หลังอัดขึ้นรูปKR150", "คลัทช์หลังอัดขึ้นรูป"), new("MD90", "คลัทช์หลังอัดขึ้นรูปMD90", "คลัทช์หลังอัดขึ้นรูป"), new("NSR", "คลัทช์หลังอัดขึ้นรูปNSR", "คลัทช์หลังอัดขึ้นรูป"),
        new("RXZ", "คลัทช์หลังอัดขึ้นรูปRXZ", "คลัทช์หลังอัดขึ้นรูป"), new("VR150", "คลัทช์หลังอัดขึ้นรูปVR150", "คลัทช์หลังอัดขึ้นรูป"), new("RX100", "คลัทช์หลังอัดขึ้นรูปRX100", "คลัทช์หลังอัดขึ้นรูป"), new("AR125", "คลัทช์หลังอัดขึ้นรูปAR125", "คลัทช์หลังอัดขึ้นรูป"),
        new("TS125", "คลัทช์หลังอัดขึ้นรูปTS125", "คลัทช์หลังอัดขึ้นรูป"), new("Y100", "คลัทช์หลังอัดขึ้นรูปY100", "คลัทช์หลังอัดขึ้นรูป"), new("YL2", "คลัทช์หลังอัดขึ้นรูปYL2", "คลัทช์หลังอัดขึ้นรูป"), new("WAVE", "คลัทช์หลังอัดขึ้นรูปWAVE125", "คลัทช์หลังอัดขึ้นรูป"),
        new("C70#1", "คลัทช์สำเร็จรูปC70#1", "คลัทช์สำเร็จรูป"), new("C70#2", "คลัทช์สำเร็จรูปC70#2", "คลัทช์สำเร็จรูป"), new("FR80", "คลัทช์สำเร็จรูปFR80", "คลัทช์สำเร็จรูป"), new("GTO", "คลัทช์สำเร็จรูปGTO", "คลัทช์สำเร็จรูป"),
        new("Y80", "คลัทช์สำเร็จรูปY80", "คลัทช์สำเร็จรูป"), new("C70#MR2", "คลัทช์สำเร็จรูปC70#MR2", "คลัทช์สำเร็จรูป"), new("A100", "คลัทช์สำเร็จรูปA100", "คลัทช์สำเร็จรูป"), new("CB100", "คลัทช์สำเร็จรูปCB100", "คลัทช์สำเร็จรูป"),
        new("KR150", "คลัทช์สำเร็จรูปKR150", "คลัทช์สำเร็จรูป"), new("MD90", "คลัทช์สำเร็จรูปMD90", "คลัทช์สำเร็จรูป"), new("NSR", "คลัทช์สำเร็จรูปNSR", "คลัทช์สำเร็จรูป"), new("RXZ", "คลัทช์สำเร็จรูปRXZ", "คลัทช์สำเร็จรูป"),
        new("VR150", "คลัทช์สำเร็จรูปVR150", "คลัทช์สำเร็จรูป"), new("RX100", "คลัทช์สำเร็จรูปRX100", "คลัทช์สำเร็จรูป"), new("AR125", "คลัทช์สำเร็จรูปAR125", "คลัทช์สำเร็จรูป"), new("TS125", "คลัทช์สำเร็จรูปTS125", "คลัทช์สำเร็จรูป"),
        new("Y100", "คลัทช์สำเร็จรูปY100", "คลัทช์สำเร็จรูป"), new("YL2", "คลัทช์สำเร็จรูปYL2", "คลัทช์สำเร็จรูป"), new("WAVE", "คลัทช์สำเร็จรูปWAVE 125", "คลัทช์สำเร็จรูป"), new("DT125MX", "คลัทช์สำเร็จรูปDT125MX", "คลัทช์สำเร็จรูป"),
        new("C70#1", "แผ่นผ้าคลัทช์C70", "แผ่นผ้าคลัทช์"), new("C70#2", "แผ่นผ้าคลัทช์C70", "แผ่นผ้าคลัทช์"), new("FR80", "แผ่นผ้าคลัทช์C70", "แผ่นผ้าคลัทช์"), new("GTO", "แผ่นผ้าคลัทช์C70", "แผ่นผ้าคลัทช์"),
        new("Y80", "แผ่นผ้าคลัทช์C70", "แผ่นผ้าคลัทช์"), new("C70#MR2", "แผ่นผ้าคลัทช์C70#MR2", "แผ่นผ้าคลัทช์"), new("A100", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("CB100", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"),
        new("KR150", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("MD90", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("NSR", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("RXZ", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"),
        new("VR150", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("RX100", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("AR125", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("TS125", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"),
        new("Y100", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("YL2", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"), new("WAVE", "แผ่นผ้าคลัทช์A100", "แผ่นผ้าคลัทช์"),
    ];

    private static readonly QaSheetButton[] Mold =
    [
        new("029", "พิมพ์029"), new("052", "พิมพ์052"), new("061", "พิมพ์061"), new("063", "พิมพ์063"),
        new("147", "พิมพ์147"), new("168", "พิมพ์168"), new("233", "พิมพ์233"), new("A100,GTOR", "พิมพ์A100"),
        new("AR125", "พิมพ์AR125"), new("C100,WAVE", "พิมพ์C100"), new("C100 DAS", "พิมพ์C100 DAS"), new("CLICK", "พิมพ์CLICK"),
        new("DT100,105", "พิมพ์DT100"), new("JOG", "พิมพ์JOG"), new("K125", "พิมพ์K125"), new("NH50,SS50", "พิมพ์NH50"),
        new("NOUVO", "พิมพ์NOUVO"), new("RX100", "พิมพ์RX100"), new("SPACY", "พิมพ์SPACY"), new("TACT", "พิมพ์TACT"),
        new("TS100,GTOF", "พิมพ์TS100"), new("V100", "พิมพ์V100"), new("WING", "พิมพ์WING"), new("XL078,078", "พิมพ์C100"),
        new("043", "พิมพ์C100"), new("BELLE,200", "พิมพ์RX100"), new("MATE U,087", "พิมพ์RX100"), new("KAZE", "พิมพ์KAZE"),
        new("068", "พิมพ์068"), new("ATTILA", "พิมพ์ATTILA"), new("143", "พิมพ์143"), new("SPARK115I", "พิมพ์RX100"),
    ];

    /// <summary>The buttons of the legacy form of a department (D, T, B); none for a department whose form is not laid out here (ฝน and บรรจุ have one button a sheet already) — its specs show by name.</summary>
    public static IReadOnlyList<QaSheetButton> OfDepartment(string departmentCode) => departmentCode.Trim().ToUpperInvariant() switch
    {
        "D" => Production("ไดคาสท์"),
        "T" => Production("ตกแต่ง"),
        "B" => Press,
        "A" => Assembly,
        "K" => Clutch,
        _ => [],
    };

    /// <summary>The buttons of <c>ตรวจสอบพิมพ์</c>.</summary>
    public static IReadOnlyList<QaSheetButton> OfMold { get; } = Mold;

    /// <summary>
    /// The buttons to show: those of the layout whose spec is there, in the layout's order; then a button for each spec no button names, by name, with the short name as caption.
    /// </summary>
    public static IReadOnlyList<QaSheetButtonView> Arrange(IReadOnlyList<QaSheetButton> layout, IReadOnlyList<QaSpecSummary> specs)
    {
        var byName = specs.GroupBy(s => s.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var buttons = layout.Where(b => byName.ContainsKey(b.SpecName)).Select(b => new QaSheetButtonView(b.Caption, byName[b.SpecName], b.Section)).ToList();
        var named = layout.Select(b => b.SpecName).ToHashSet(StringComparer.Ordinal);
        var extraSection = layout.Count > 0 && layout.Any(b => b.Section is not null) ? "อื่น ๆ" : null;
        buttons.AddRange(specs.Where(s => !named.Contains(s.Name)).OrderBy(s => s.Name, StringComparer.Ordinal).Select(s => new QaSheetButtonView(ShortName(s.Name), s, extraSection)));
        return buttons;
    }

    /// <summary>The name of a spec without its group — <c>ไดคาสท์029</c> → <c>029</c>.</summary>
    public static string ShortName(string name)
    {
        var group = QaSpecGroups.GroupOf(name);
        return group.Length > 0 && name.StartsWith(group, StringComparison.Ordinal) && name.Length > group.Length ? name[group.Length..] : name;
    }
}
