import {
    Sidebar,
    SidebarContent,
    SidebarFooter,
    SidebarGroup,
    SidebarGroupContent,
    SidebarHeader,
    SidebarMenu,
    SidebarMenuButton,
    SidebarMenuItem,
} from '@/components/ui/sidebar';
import { navLinks } from '@/constants';
import Link from 'next/link';
import Image from 'next/image';
import { OrganizationSwitcher, UserButton  } from '@clerk/nextjs';

const localAuthBypass = process.env.NODE_ENV === 'development' &&
    process.env.NEXT_PUBLIC_LOCAL_AUTH_BYPASS === 'true';

export function AppSidebar() {
    return (
        <Sidebar >
            <SidebarHeader className="px-5 py-2">
                <Image
                    src="/logos/logo_althera_blanc.png"
                    alt="Logo"
                    width={100}
                    height={100}
                    priority
                />
            </SidebarHeader>

            <SidebarContent>
                <SidebarGroup>
                    <SidebarGroupContent>
                        <SidebarMenu>
                            {navLinks.map((link) => (
                                <SidebarMenuItem key={link.label}>
                                    <SidebarMenuButton asChild>
                                        <Link
                                            href={link.href}
                                        >
                                            <span className="font-semibold">{link.label}</span>
                                        </Link>
                                    </SidebarMenuButton>
                                </SidebarMenuItem>
                            ))}
                        </SidebarMenu>
                    </SidebarGroupContent>
                </SidebarGroup>
            </SidebarContent>

            <SidebarFooter className="mt-auto">
                {localAuthBypass ? (
                    <span className="px-2 text-sm text-muted-foreground">Local development user</span>
                ) : <>
                    <UserButton showName appearance={{variables: {colorForeground: 'hsl(var(--primary-foreground))' }}} />
                    <OrganizationSwitcher appearance={{variables: {colorNeutral: 'hsl(var(--primary-foreground))' }}} />
                </>}
            </SidebarFooter>
        </Sidebar>
    )
}
