namespace WarriorsGuild {
    export class ProfileService {
        profileUrl: string = '/api/profile';

        getProgress = (userId: string, success: (parm: ProfileProgress) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.profileUrl}/${userId}/progress`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        retrieveProfileData = (userId: string, success: (parm: Profile) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.profileUrl}/${userId}`,
                success: success,
                error: error
            });
        }

		setWarriorProfile = (warriorId: string, error: (err: JQueryXHR) => void): void => {
			WarriorsGuild.serviceBase.post({
				url: '/api/profile/setactivewarrior',
				data: `"${warriorId}"`,
				error: error
			});
		}

		togglePreviewMode = (success: () => void, error: (err: JQueryXHR) => void): void => {
			WarriorsGuild.serviceBase.post({
				url: '/api/profile/togglepreviewmode',
				success: success,
				error: error
			});
		}
    }
}
(function __wgMerge__(g: any, ns: any) { g.WarriorsGuild = g.WarriorsGuild || {}; for (var k in ns) g.WarriorsGuild[k] = (ns as any)[k]; })(typeof globalThis !== 'undefined' ? globalThis : window, WarriorsGuild);
export {};
