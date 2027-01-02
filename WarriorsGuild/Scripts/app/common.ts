
namespace WarriorsGuild {
    export interface Fragment {
        state: string;
		access_token: string;
		hash: string;
    }

    export class common {
        static getFragment(): Fragment;
        static getFragment(): Object;
        static getFragment(): any {
			if ( window.location.hash.indexOf( "#" ) === 0 && window.location.hash !== '#_=_') {
                return common.parseQueryString(window.location.hash.substr(1));
            } else {
                return {};
            }
        }

        static parseQueryString(queryString): Fragment;
        static parseQueryString(queryString): Object;
        static parseQueryString(queryString): any {
            var data = {},
                pairs, pair, separatorIndex, escapedKey, escapedValue, key, value;

            if (queryString === null) {
                return data;
            }

            pairs = queryString.split("&");

            for (var i = 0; i < pairs.length; i++) {
                pair = pairs[i];
                separatorIndex = pair.indexOf("=");

                if (separatorIndex === -1) {
                    escapedKey = pair;
                    escapedValue = null;
                } else {
                    escapedKey = pair.substr(0, separatorIndex);
                    escapedValue = pair.substr(separatorIndex + 1);
                }

                key = decodeURIComponent(escapedKey);
                value = decodeURIComponent(escapedValue);

                data[key] = value;
            }

            return data;
        }
    }

    export class BaseRequirement {
        id: string;
        actionToComplete: string;
        warriorCompleted: string;
        guardianCompleted: string;
        warriorCompletedTs: string;
        guardianReviewedTs: string;
        weight: number;
        requireAttachment: boolean;
        attachments: [{
            id: string;
        }];
        seeHowLink: string;
    }

    export interface FieldError {
        key: string;
        messages: string[];
    }

    export interface ParsedResponseError {
        message: string;
        fieldErrors: FieldError[];
    }

    export class ResponseErrorParser {
        parse( err: JQueryXHR ): ParsedResponseError {
            var body = this.readBody( err );
            var fieldErrors = this.readFieldErrors( body );
            var message = '';
            if ( body ) {
                message = body.detail || this.joinMessages( fieldErrors ) || body.title || '';
            }
            return { message: message, fieldErrors: fieldErrors };
        }

        private readBody( err: JQueryXHR ): any {
            if ( !err ) {
                return null;
            }
            if ( err.responseJSON ) {
                return err.responseJSON;
            }
            if ( !err.responseText ) {
                return null;
            }
            try {
                return JSON.parse( err.responseText );
            }
            catch ( _e ) {
                return null;
            }
        }

        private readFieldErrors( body: any ): FieldError[] {
            var fieldErrors: FieldError[] = [];
            if ( !body || !body.errors ) {
                return fieldErrors;
            }
            for ( var key in body.errors ) {
                if ( !body.errors.hasOwnProperty( key ) ) {
                    continue;
                }
                var value = body.errors[ key ];
                var messages = typeof value === 'string' ? [ value ] : value;
                if ( messages && messages.length ) {
                    fieldErrors.push( { key: key, messages: messages } );
                }
            }
            return fieldErrors;
        }

        private joinMessages( fieldErrors: FieldError[] ): string {
            var parts: string[] = [];
            for ( var i = 0; i < fieldErrors.length; i++ ) {
                parts = parts.concat( fieldErrors[ i ].messages );
            }
            return parts.join( ' ' );
        }
    }

    export class FormValidationDisplay {
        private parser: ResponseErrorParser;

        constructor( parser: ResponseErrorParser ) {
            this.parser = parser;
        }

        clear( form: any ): void {
            var $form = this.asForm( form );
            if ( !$form.length ) {
                return;
            }
            $form.find( '[data-valmsg-for]' )
                .removeClass( 'field-validation-error' )
                .addClass( 'field-validation-valid' )
                .empty();
            $form.find( '.input-validation-error' ).removeClass( 'input-validation-error' );
            var $summary = this.summaryNode( $form );
            if ( $summary.length ) {
                $summary.removeClass( 'validation-summary-errors' ).addClass( 'validation-summary-valid' );
                var $list = $summary.find( 'ul' );
                if ( $list.length ) {
                    $list.empty().append( $( '<li />' ).css( 'display', 'none' ) );
                }
                else {
                    $summary.empty();
                }
            }
        }

        apply( form: any, err: JQueryXHR ): ParsedResponseError {
            var parsed = this.parser.parse( err );
            this.applyParsed( form, parsed );
            return parsed;
        }

        applyParsed( form: any, parsed: ParsedResponseError ): void {
            var $form = this.asForm( form );
            this.clear( $form );
            if ( !$form.length || !parsed ) {
                return;
            }

            var unmatched: string[] = [];
            var fieldErrors = parsed.fieldErrors || [];
            for ( var i = 0; i < fieldErrors.length; i++ ) {
                var fieldError = fieldErrors[ i ];
                var formKey = this.resolveFormKey( $form, fieldError.key );
                if ( formKey ) {
                    this.paintField( $form, formKey, fieldError.messages );
                }
                else {
                    this.appendMessages( unmatched, fieldError.messages );
                }
            }

            if ( unmatched.length === 0 && fieldErrors.length === 0 && parsed.message ) {
                unmatched.push( parsed.message );
            }

            if ( unmatched.length > 0 ) {
                this.paintSummary( $form, unmatched );
            }
        }

        private resolveFormKey( $form: JQuery, key: string ): string {
            if ( !key ) {
                return '';
            }
            if ( this.fieldNode( $form, key ).length ) {
                return key;
            }
            var trailing = this.trailingSegment( key );
            var matches: string[] = [];
            $form.find( '[data-valmsg-for]' ).each( function () {
                var formKey = $( this ).attr( 'data-valmsg-for' ) || '';
                if ( formKey === trailing || formKey.lastIndexOf( '.' + trailing ) === formKey.length - trailing.length - 1 ) {
                    if ( matches.indexOf( formKey ) < 0 ) {
                        matches.push( formKey );
                    }
                }
            } );
            if ( matches.length === 1 ) {
                return matches[ 0 ];
            }
            if ( $form.find( '[name="' + this.escapeAttr( key ) + '"]' ).length ) {
                return key;
            }
            return '';
        }

        private paintField( $form: JQuery, key: string, messages: string[] ): void {
            var $container = this.fieldNode( $form, key );
            var text = messages.join( ' ' );
            if ( $container.length ) {
                $container.removeClass( 'field-validation-valid' ).addClass( 'field-validation-error' ).text( text );
            }
            $form.find( '[name="' + this.escapeAttr( key ) + '"]' ).addClass( 'input-validation-error' );
        }

        private paintSummary( $form: JQuery, messages: string[] ): void {
            var $summary = this.summaryNode( $form );
            if ( !$summary.length ) {
                return;
            }
            $summary.removeClass( 'validation-summary-valid' ).addClass( 'validation-summary-errors' );
            var $list = $summary.find( 'ul' );
            if ( !$list.length ) {
                $list = $( '<ul />' ).appendTo( $summary );
            }
            $list.empty();
            for ( var i = 0; i < messages.length; i++ ) {
                $( '<li />' ).text( messages[ i ] ).appendTo( $list );
            }
        }

        private fieldNode( $form: JQuery, key: string ): JQuery {
            return $form.find( '[data-valmsg-for="' + this.escapeAttr( key ) + '"]' );
        }

        private summaryNode( $form: JQuery ): JQuery {
            var $summary = $form.find( '[data-valmsg-summary="true"]' );
            if ( $summary.length ) {
                return $summary.first();
            }
            return $form.find( '.validation-summary-errors, .validation-summary-valid' ).first();
        }

        private asForm( form: any ): JQuery {
            if ( !form ) {
                return $( [] );
            }
            var $form = form.jquery ? form : $( form );
            if ( $form.is( 'form' ) ) {
                return $form;
            }
            var nested = $form.find( 'form' ).first();
            return nested.length ? nested : $form;
        }

        private trailingSegment( key: string ): string {
            var index = key.lastIndexOf( '.' );
            return index >= 0 ? key.substr( index + 1 ) : key;
        }

        private appendMessages( target: string[], messages: string[] ): void {
            for ( var i = 0; i < messages.length; i++ ) {
                if ( target.indexOf( messages[ i ] ) < 0 ) {
                    target.push( messages[ i ] );
                }
            }
        }

        private escapeAttr( value: string ): string {
            return String( value ).replace( /\\/g, '\\\\' ).replace( /"/g, '\\"' );
        }
    }

    export const responseErrorParser = new ResponseErrorParser();
    export const formValidationDisplay = new FormValidationDisplay( responseErrorParser );

    export function ParseResponseErrorWithLeadingPeriod(err: JQueryXHR) {
        var response = ParseResponseError(err);
        return response > '' ? `. ${response}` : '';
	}
    export function ParseResponseError(err: JQueryXHR ) {
        return responseErrorParser.parse( err ).message;
    }

    export function isValidUrl(inputString: string): boolean {
        var expression = /[-a-zA-Z0-9@:%._\+~#=]{1,256}\.[a-zA-Z0-9()]{1,6}\b([-a-zA-Z0-9()@:%_\+.~#?&//=]*)?/gi;
        var regex = new RegExp(expression);
        
        return regex.test(inputString);
    }
}
(function __wgMerge__(g: any, ns: any) { g.WarriorsGuild = g.WarriorsGuild || {}; for (var k in ns) g.WarriorsGuild[k] = (ns as any)[k]; })(typeof globalThis !== 'undefined' ? globalThis : window, WarriorsGuild);
export {};
