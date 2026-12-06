mergeInto(LibraryManager.library, {
    NumberBattleIsTapTapMiniGame: function () {
        // The pinned TapTap exporter sets both globals before starting Unity.
        return typeof GameGlobal !== 'undefined' && GameGlobal &&
            GameGlobal.managerConfig &&
            GameGlobal.TJWASMSDK &&
            typeof GameGlobal.TJWASMSDK.TJCreateRewardedVideoAd === 'function' ? 1 : 0;
    }
});
