namespace WarriorsGuild {
    export class GuardianService {
        guardianUrl: string = '/api/guardian';

        getDashboard = (success: (parm: GuardianDashboard) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.guardianUrl}/dashboard`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getWarriors = (success: (parm: Warrior[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.guardianUrl}/warriors`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getSummary = (success: (parm: Guardian) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.guardianUrl}/summary`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        canAddWarrior = (success: (parm: Boolean) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.guardianUrl}/canaddwarrior`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        confirmVideoWatched = (success: () => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.guardianUrl}/confirmvideowatched`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }
    }
}
(function __wgMerge__(g: any, ns: any) { g.WarriorsGuild = g.WarriorsGuild || {}; for (var k in ns) g.WarriorsGuild[k] = (ns as any)[k]; })(typeof globalThis !== 'undefined' ? globalThis : window, WarriorsGuild);
export {};
