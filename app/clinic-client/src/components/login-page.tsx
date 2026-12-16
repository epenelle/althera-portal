import { SignInButton, SignUpButton } from '@clerk/nextjs';
import { Button } from '@/components/ui/button';

export function LoginPage() {
    return (
        <div className="w-full max-w-md rounded-2xl border border-border bg-background/80 p-8 shadow-lg backdrop-blur">
            <div className="flex flex-col items-center gap-4">
                    <img
                        src="/logos/logo_althera_bleu.png"
                        alt="Althera"
                        className="h-10 w-auto"
                    />
                <div className="text-center">
                    <p className="mt-1 text-sm text-muted-foreground">
                        Connectez-vous pour accéder à votre espace de travail.
                    </p>
                </div>
            </div>

            <div className="mt-8 flex flex-col gap-3">
                <SignInButton>
                    <Button className="h-11 w-full rounded-xl bg-primary text-primary-foreground hover:bg-primary/90 active:bg-primary/80">
                        Se connecter
                    </Button>
                </SignInButton>
                <SignUpButton>
                    <Button variant="secondary" className="h-11 w-full rounded-xl border border-border active:bg-secondary/70">
                        S'inscrire
                    </Button>
                </SignUpButton>
            </div>
        </div>
    );
}
