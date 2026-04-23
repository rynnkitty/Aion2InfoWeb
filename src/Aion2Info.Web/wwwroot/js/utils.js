// Aion2Info 숫자 포맷팅 유틸리티 (PRD 10.4절)

/**
 * DPS 포맷: 만 단위 축약
 * 예: 5200000 → "520만"  /  365000 → "365,000"
 */
function formatDps(value) {
    if (value === null || value === undefined) return '-';
    if (value >= 10000) {
        const man = Math.floor(value / 10000);
        const remainder = value % 10000;
        if (remainder === 0) return man.toLocaleString() + '만';
        return (value / 10000).toFixed(1) + '만';
    }
    return value.toLocaleString();
}

/**
 * 피해량 포맷: 억/만 단위 축약
 * 예: 2400000000 → "24억"  /  45000000 → "4500만"
 */
function formatDamage(value) {
    if (value === null || value === undefined) return '-';
    if (value >= 100000000) {
        const eok = value / 100000000;
        return eok % 1 === 0 ? eok + '억' : eok.toFixed(1) + '억';
    }
    if (value >= 10000) {
        const man = value / 10000;
        return man % 1 === 0 ? man.toLocaleString() + '만' : man.toFixed(0) + '만';
    }
    return value.toLocaleString();
}

/**
 * 전투 시간 포맷: 초 → "X분 Y초" 또는 "Y초"
 * 예: 183.5 → "3분 3초"  /  45 → "45초"
 */
function formatTime(seconds) {
    if (seconds === null || seconds === undefined) return '-';
    const totalSec = Math.floor(seconds);
    const min = Math.floor(totalSec / 60);
    const sec = totalSec % 60;
    if (min > 0) return min + '분 ' + sec + '초';
    return sec + '초';
}

/**
 * 비율 포맷: "35.5%"
 */
function formatPercent(value) {
    if (value === null || value === undefined) return '-';
    return value.toFixed(1) + '%';
}
