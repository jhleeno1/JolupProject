#include <signal.h>
#include <stdio.h>
#include <unistd.h>

int main(void)
{
    sigset_t new_set;

    sigemptyset(&new_set);
    sigaddset(&new_set, SIGINT);

    if (sigprocmask(SIG_BLOCK, &new_set, NULL) == -1) {
        perror("sigprocmask");
        return 1;
    }

    while (1) {
        printf("Suwon University\n");
        sleep(1);
    }

    return 0;
}
